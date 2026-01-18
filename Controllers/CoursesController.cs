using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Rendering;
using SMS.Data;
using SMS.Models.Entities;

namespace SMS.Controllers
{
    [Authorize(Roles = "Admin,Teacher")] //
    public class CoursesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public CoursesController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // 🟢 INDEX: Role-based filtering
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);

            if (User.IsInRole("Admin"))
            {
                
                return View(await _context.Courses.Include(c => c.Teacher).ThenInclude(t => t.User).ToListAsync());
            }

           
            var teacher = await _context.Teachers.FirstOrDefaultAsync(t => t.UserId == userId);
            if (teacher == null) return NotFound();

            var myCourses = await _context.Courses
                .Include(c => c.Teacher).ThenInclude(t => t.User)
                .Where(c => c.TeacherId == teacher.Id)
                .ToListAsync();

            return View(myCourses);
        }

        // 🔵 DETAILS:
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var course = await _context.Courses
                .Include(c => c.Teacher).ThenInclude(t => t.User)
                .Include(c => c.Enrollments).ThenInclude(e => e.Student).ThenInclude(s => s.User)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (course == null) return NotFound();

            return View(course);
        }

        // 🟡 CREATE (GET):
        public IActionResult Create()
        {
            
            ViewBag.TeacherId = new SelectList(_context.Teachers.Include(t => t.User), "Id", "User.FullName");
            return View();
        }
        // create post
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Course course)
        {
           
            var codeExists = await _context.Courses.AnyAsync(c => c.CourseCode == course.CourseCode);
            if (codeExists)
            {
                ModelState.AddModelError("CourseCode", $"This Course code (, '{course.CourseCode}' ) Already Exsists .");
            }

            ModelState.Remove("Teacher");
            ModelState.Remove("Enrollments");

            if (ModelState.IsValid)
            {
                _context.Add(course);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            ViewBag.TeacherId = new SelectList(_context.Teachers.Include(t => t.User), "Id", "User.FullName", course.TeacherId);
            return View(course);
        }

        // 🟠 EDIT (GET): 
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var course = await _context.Courses.FindAsync(id);
            if (course == null) return NotFound();

            ViewBag.TeacherId = new SelectList(_context.Teachers.Include(t => t.User), "Id", "User.FullName", course.TeacherId);
            return View(course);
        }

        // 🟠 EDIT (POST): Data save karna
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Course course)
        {
            if (id != course.Id) return NotFound();

            
            var codeExists = await _context.Courses.AnyAsync(c => c.CourseCode == course.CourseCode && c.Id != id);
            if (codeExists)
            {
                ModelState.AddModelError("CourseCode", "Already Exists.");
            }

            ModelState.Remove("Teacher");
            if (ModelState.IsValid)
            {
                _context.Update(course);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewBag.TeacherId = new SelectList(_context.Teachers.Include(t => t.User), "Id", "User.FullName", course.TeacherId);
            return View(course);
        }
    }
}