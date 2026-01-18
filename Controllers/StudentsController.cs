using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Rotativa.AspNetCore;
using SMS.Data;
using SMS.Models.Entities;
using SMS.Models.ViewModels;

namespace SMS.Controllers
{
    [Authorize(Roles = "Admin,Teacher,Student")]
    public class StudentsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public StudentsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // 🟢 INDEX: List of Students
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            if (User.IsInRole("Admin"))
            {
                return View(await _context.Students.Include(s => s.User).ToListAsync());
            }

            if (User.IsInRole("Teacher"))
            {
                var teacher = await _context.Teachers.FirstOrDefaultAsync(t => t.UserId == userId);
                if (teacher == null) return NotFound("Teacher Profile Not Found");

                var myStudents = await _context.Enrollments
                    .Where(e => e.Course.TeacherId == teacher.Id)
                    .Select(e => e.Student)
                    .Distinct()
                    .Include(s => s.User)
                    .ToListAsync();

                return View(myStudents);
            }
            return View(new List<Student>());
        }

        // 🔵 NEW: ENROLL NOW (Self-Enrollment for Students)
        [HttpPost]
        [Authorize(Roles = "Student")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EnrollNow(int courseId)
        {
            var userId = _userManager.GetUserId(User);
            var student = await _context.Students.FirstOrDefaultAsync(s => s.UserId == userId);

            if (student == null) return NotFound("Student profile not found.");

            // Check if already enrolled to prevent duplicates
            var isAlreadyEnrolled = await _context.Enrollments
                .AnyAsync(e => e.StudentId == student.Id && e.CourseId == courseId);

            if (!isAlreadyEnrolled)
            {
                var enrollment = new Enrollment
                {
                    StudentId = student.Id,
                    CourseId = courseId,
                    EnrollmentDate = DateTime.Now,
                    Grade = "Pending" // Default status
                };

                _context.Enrollments.Add(enrollment);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Successfully enrolled in the course!";
            }
            else
            {
                TempData["Error"] = "You are already enrolled in this course.";
            }

            return RedirectToAction("StudentIndex", "Dashboard");
        }

        // 🟡 CREATE: Admin Student Registration
        [Authorize(Roles = "Admin")]
        public IActionResult Create() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(Student student, string Email, string Password, string FullName)
        {
            if (ModelState.IsValid)
            {
                var userExists = await _userManager.FindByEmailAsync(Email);
                if (userExists != null)
                {
                    ModelState.AddModelError("Email", "Email already registered.");
                    return View(student);
                }

                var user = new ApplicationUser { UserName = Email, Email = Email, FullName = FullName };
                var result = await _userManager.CreateAsync(user, Password);

                if (result.Succeeded)
                {
                    await _userManager.AddToRoleAsync(user, "Student");
                    student.UserId = user.Id;
                    _context.Add(student);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }
            return View(student);
        }

        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            // Include the User so we can edit the FullName
            var student = await _context.Students
                .Include(s => s.User)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (student == null) return NotFound();

            return View(student);
        }

        // 🟠 EDIT (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> Edit(int id, Student student, string FullName)
        {
            if (id != student.Id) return NotFound();
            ModelState.Remove("User");

            if (ModelState.IsValid)
            {
                var existingStudent = await _context.Students.Include(s => s.User).FirstOrDefaultAsync(s => s.Id == id);
                if (existingStudent != null)
                {
                    existingStudent.StudentRegId = student.StudentRegId;
                    existingStudent.Department = student.Department;
                    existingStudent.DateOfBirth = student.DateOfBirth;
                    if (existingStudent.User != null) existingStudent.User.FullName = FullName;

                    _context.Update(existingStudent);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
            }
            return View(student);
        }
        //Delete GET
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var student = await _context.Students
                .Include(s => s.User)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (student == null) return NotFound();

            return View(student);
        }

        // 🔴 DELETE (POST)
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var student = await _context.Students.Include(s => s.User).FirstOrDefaultAsync(s => s.Id == id);
            if (student != null)
            {
                if (student.User != null) await _userManager.DeleteAsync(student.User);
                _context.Students.Remove(student);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        // 📄 PDF TRANSCRIPT
        public async Task<IActionResult> DownloadTranscript(int? id)
        {
            var userId = _userManager.GetUserId(User);
            int targetId;

            if (id == null && User.IsInRole("Student"))
            {
                var student = await _context.Students.FirstOrDefaultAsync(s => s.UserId == userId);
                if (student == null) return NotFound();
                targetId = student.Id;
            }
            else if (id != null)
            {
                targetId = id.Value;
            }
            else
            {
                return BadRequest("Student ID required.");
            }

            var studentData = await _context.Students
                .Include(s => s.User)
                .Include(s => s.Enrollments).ThenInclude(e => e.Course)
                .FirstOrDefaultAsync(s => s.Id == targetId);

            if (studentData == null) return NotFound();

            // Calculate GPA (Average)
            var gradedEnrollments = studentData.Enrollments.Where(e => e.Marks != null).ToList();
            double totalMarks = gradedEnrollments.Sum(e => (double)e.Marks!);
            double avgMarks = gradedEnrollments.Any() ? totalMarks / gradedEnrollments.Count : 0;

            var viewModel = new TranscriptViewModel
            {
                Student = studentData,
                Enrollments = studentData.Enrollments.ToList(),
                TotalGPA = avgMarks
            };

            return new ViewAsPdf("TranscriptPDF", viewModel)
            {
                FileName = $"Transcript_{studentData.StudentRegId}.pdf",
                PageSize = Rotativa.AspNetCore.Options.Size.A4
            };
        }
    }
}