using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SMS.Models.Entities;
using SMS.Models.ViewModels;
using SMS.Data;

[Authorize]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public DashboardController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        if (User.IsInRole("Student")) return RedirectToAction(nameof(StudentIndex));
        if (User.IsInRole("Teacher")) return RedirectToAction(nameof(TeacherIndex));

        // Admin Dashboard Logic
        var viewModel = new DashboardViewModel
        {
            TotalStudents = await _context.Students.CountAsync(),
            TotalTeachers = await _context.Teachers.CountAsync(),
            TotalCourses = await _context.Courses.CountAsync(),
            TotalEnrollments = await _context.Enrollments.CountAsync(),
            RecentStudents = await _context.Students.Include(s => s.User)
                .OrderByDescending(s => s.Id).Take(5).ToListAsync(),
            RecentEnrollments = await _context.Enrollments
                .Include(e => e.Student).ThenInclude(s => s.User)
                .Include(e => e.Course)
                .OrderByDescending(e => e.Id).Take(5).ToListAsync()
        };
        return View(viewModel);
    }

    [Authorize(Roles = "Student")]
    public async Task<IActionResult> StudentIndex()
    {
        var userId = _userManager.GetUserId(User);
        var student = await _context.Students
            .Include(s => s.User)
            .Include(s => s.Enrollments!).ThenInclude(e => e.Course).ThenInclude(c => c.Teacher).ThenInclude(t => t.User)
            .FirstOrDefaultAsync(s => s.UserId == userId);

        if (student == null) return NotFound();

        var enrolledCourseIds = student.Enrollments.Select(e => e.CourseId).ToList();
        var offeredCourses = await _context.Courses
            .Include(c => c.Teacher).ThenInclude(t => t.User)
            .Where(c => !enrolledCourseIds.Contains(c.Id))
            .ToListAsync();

        return View(new StudentDashboardViewModel
        {
            StudentName = student.User?.FullName ?? "Student",
            RegId = student.StudentRegId,
            MyCourses = student.Enrollments?.ToList() ?? new List<Enrollment>(),
            OfferedCourses = offeredCourses,
            MyGPA = 0.0
        });
    }

    [Authorize(Roles = "Teacher")]
    public async Task<IActionResult> TeacherIndex()
    {
        var userId = _userManager.GetUserId(User);
        var teacher = await _context.Teachers
            .Include(t => t.User)
            .Include(t => t.Courses)
            .FirstOrDefaultAsync(t => t.UserId == userId);

        if (teacher == null) return NotFound("Teacher record not found.");

        // Fetch counts for the stats cards
        var viewModel = new TeacherDashboardViewModel
        {
            TeacherName = teacher.User?.FullName ?? "Teacher",
            MyCourses = teacher.Courses?.ToList() ?? new List<Course>(),
            AssignedCoursesCount = teacher.Courses?.Count ?? 0,
            TotalStudentsCount = await _context.Enrollments
         .Where(e => e.Course.TeacherId == teacher.Id)
         .Select(e => e.StudentId).Distinct().CountAsync(),
            // ADD THIS LINE 👇 or the view will crash
            RecentAttendances = await _context.Attendances
         .Where(a => a.Course.TeacherId == teacher.Id)
         .OrderByDescending(a => a.Date).Take(5).ToListAsync()
        };

        return View(viewModel);
    }
}