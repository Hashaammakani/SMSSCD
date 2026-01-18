using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SMS.Data;
using SMS.Models.Entities;
using SMS.Services;
using Microsoft.AspNetCore.Authorization;

namespace SMS.Controllers
{
    [Authorize]
    public class EnrollmentsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IEmailService _emailService;

        public EnrollmentsController(ApplicationDbContext context, IEmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }

        // --- NEW TEACHER ACTIONS ---

        // A. View Registered Students for a specific course
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> CourseStudents(int courseId)
        {
            var enrollments = await _context.Enrollments
                .Where(e => e.CourseId == courseId)
                .Include(e => e.Student).ThenInclude(s => s.User)
                .Include(e => e.Course)
                .ToListAsync();

            var course = await _context.Courses.FindAsync(courseId);
            ViewBag.CourseTitle = course?.Title ?? "Course";

            return View(enrollments);
        }

        // B. View list to Update Marks for a specific course
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> UpdateCourseMarks(int courseId)
        {
            var enrollments = await _context.Enrollments
                .Where(e => e.CourseId == courseId)
                .Include(e => e.Student).ThenInclude(s => s.User)
                .Include(e => e.Course)
                .ToListAsync();

            var course = await _context.Courses.FindAsync(courseId);
            ViewBag.CourseTitle = course?.Title ?? "Course";

            return View(enrollments);
        }

        // --- UPDATED CORE LOGIC ---

        // 1. INDEX
        public async Task<IActionResult> Index()
        {
            var enrollments = await _context.Enrollments
                .Include(e => e.Course)
                .Include(e => e.Student).ThenInclude(s => s.User)
                .ToListAsync();
            return View(enrollments);
        }

        // 2. CREATE (GET)
        public IActionResult Create()
        {
            ViewBag.StudentId = new SelectList(_context.Students.Include(s => s.User), "Id", "User.FullName");
            ViewBag.CourseId = new SelectList(_context.Courses, "Id", "Title");
            return View();
        }

        // 3. CREATE (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Enrollment enrollment)
        {
            ModelState.Remove("Student");
            ModelState.Remove("Course");

            if (ModelState.IsValid)
            {
                _context.Add(enrollment);
                await _context.SaveChangesAsync();
                await SendEnrollmentEmail(enrollment);
                return RedirectToAction(nameof(Index));
            }

            ViewBag.StudentId = new SelectList(_context.Students.Include(s => s.User), "Id", "User.FullName", enrollment.StudentId);
            ViewBag.CourseId = new SelectList(_context.Courses, "Id", "Title", enrollment.CourseId);
            return View(enrollment);
        }

        // 4. EDIT (GET)
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var enrollment = await _context.Enrollments
                .Include(e => e.Student).ThenInclude(s => s.User)
                .Include(e => e.Course)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (enrollment == null) return NotFound();
            return View(enrollment);
        }

        // 4. EDIT (POST) - With Improved Redirection
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Enrollment enrollment)
        {
            ModelState.Remove("Student");
            ModelState.Remove("Course");

            if (ModelState.IsValid)
            {
                // Grade calculation logic
                if (enrollment.Marks >= 85) enrollment.Grade = "A";
                else if (enrollment.Marks >= 70) enrollment.Grade = "B";
                else if (enrollment.Marks >= 50) enrollment.Grade = "C";
                else enrollment.Grade = "F";

                _context.Update(enrollment);
                await _context.SaveChangesAsync();
                await SendGradeUpdateEmail(enrollment);

                // If user is a teacher, go back to the course list, otherwise go to index
                if (User.IsInRole("Teacher"))
                {
                    return RedirectToAction(nameof(UpdateCourseMarks), new { courseId = enrollment.CourseId });
                }
                return RedirectToAction(nameof(Index));
            }
            return View(enrollment);
        }

        // 5. DELETE
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var enrollment = await _context.Enrollments
                .Include(e => e.Student).ThenInclude(s => s.User)
                .Include(e => e.Course)
                .FirstOrDefaultAsync(m => m.Id == id);
            return View(enrollment);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var enrollment = await _context.Enrollments.FindAsync(id);
            if (enrollment != null) _context.Enrollments.Remove(enrollment);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // --- PRIVATE HELPER METHODS FOR EMAIL ---

        private async Task SendEnrollmentEmail(Enrollment enrollment)
        {
            try
            {
                var student = await _context.Students.Include(s => s.User).FirstOrDefaultAsync(s => s.Id == enrollment.StudentId);
                var course = await _context.Courses.FindAsync(enrollment.CourseId);
                if (student?.User != null && course != null)
                {
                    string subject = "Course Enrollment Confirmation";
                    string body = $"<h4>Hello {student.User.FullName},</h4><p>You have been enrolled in <b>{course.Title}</b>.</p>";
                    await _emailService.SendEmailAsync(student.User.Email, subject, body);
                }
            }
            catch { }
        }

        private async Task SendGradeUpdateEmail(Enrollment enrollment)
        {
            try
            {
                var student = await _context.Students.Include(s => s.User).FirstOrDefaultAsync(s => s.Id == enrollment.StudentId);
                var course = await _context.Courses.FindAsync(enrollment.CourseId);
                if (student?.User != null && course != null)
                {
                    string subject = "Grade Updated";
                    string body = $"<h4>Hello {student.User.FullName},</h4><p>Your marks for <b>{course.Title}</b>: {enrollment.Marks} (Grade: {enrollment.Grade}).</p>";
                    await _emailService.SendEmailAsync(student.User.Email, subject, body);
                }
            }
            catch { }
        }
    }
}