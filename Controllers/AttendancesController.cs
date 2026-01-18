using Microsoft.AspNetCore.Authorization; // Added for security
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SMS.Data;
using SMS.Models.Entities;

namespace SMS.Controllers
{
    [Authorize] // Everyone must be logged in
    public class AttendancesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AttendancesController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Attendances
        public async Task<IActionResult> Index(int? courseId)
        {
            var userId = _userManager.GetUserId(User);

            // Ensure you Include related data so 'item.Student' and 'item.Course' aren't null
            var query = _context.Attendances
                .Include(a => a.Course)
                .Include(a => a.Student).ThenInclude(s => s.User)
                .AsQueryable();

            if (User.IsInRole("Student"))
            {
                query = query.Where(a => a.Student.UserId == userId);
            }

            if (courseId.HasValue)
            {
                query = query.Where(a => a.CourseId == courseId.Value);
            }

            var attendanceList = await query.ToListAsync();

            // This 'attendanceList' must be passed into the View to fix your error
            return View(attendanceList);
        }

        // GET: Attendances/Create - ONLY TEACHERS
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> Create(int? courseId)
        {
            var userId = _userManager.GetUserId(User);
            var teacher = await _context.Teachers.FirstOrDefaultAsync(t => t.UserId == userId);

            if (teacher == null) return Unauthorized();

            // 🟢 Filter: Only show this teacher's courses
            var teacherCourses = _context.Courses.Where(c => c.TeacherId == teacher.Id);
            ViewBag.CourseId = new SelectList(teacherCourses, "Id", "Title", courseId);

            // 🟢 Logic: If a course is selected, only show enrolled students
            if (courseId.HasValue)
            {
                var enrolledStudents = await _context.Enrollments
                    .Where(e => e.CourseId == courseId.Value)
                    .Include(e => e.Student.User)
                    .Select(e => new {
                        Id = e.StudentId,
                        FullName = e.Student.User.FullName
                    })
                    .ToListAsync();

                ViewBag.StudentId = new SelectList(enrolledStudents, "Id", "FullName");
            }
            else
            {
                // Empty list if no course is selected yet
                ViewBag.StudentId = new SelectList(Enumerable.Empty<SelectListItem>());
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> Create(Attendance attendance)
        {
            ModelState.Remove("Student");
            ModelState.Remove("Course");

            if (ModelState.IsValid)
            {
                _context.Add(attendance);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index), new { courseId = attendance.CourseId });
            }
            return View(attendance);
        }

        // GET: Attendances/Edit - ONLY TEACHERS
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var attendance = await _context.Attendances.FindAsync(id);
            if (attendance == null) return NotFound();

            // 🟢 Logic: Only show students enrolled in the course associated with this attendance record
            var enrolledStudents = await _context.Enrollments
                .Where(e => e.CourseId == attendance.CourseId)
                .Include(e => e.Student.User)
                .Select(e => new {
                    Id = e.StudentId,
                    FullName = e.Student.User.FullName
                })
                .ToListAsync();

            ViewBag.StudentId = new SelectList(enrolledStudents, "Id", "FullName", attendance.StudentId);
            ViewBag.CourseId = new SelectList(_context.Courses, "Id", "Title", attendance.CourseId);

            return View(attendance);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Teacher")]
        public async Task<IActionResult> Edit(int id, Attendance attendance)
        {
            if (id != attendance.Id) return NotFound();

            ModelState.Remove("Student");
            ModelState.Remove("Course");

            if (ModelState.IsValid)
            {
                _context.Update(attendance);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index), new { courseId = attendance.CourseId });
            }
            return View(attendance);
        }
    }
}