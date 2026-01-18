using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization; // 👈 Authorization ke liye
using SMS.Data;
using SMS.Models.Entities;
using SMS.Services;

namespace SMS.Controllers
{
    [Authorize(Roles = "Admin")] // 👈 Security: Teachers ki management sirf Admin kar sakta hai
    public class TeachersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IEmailService _emailService;

        public TeachersController(ApplicationDbContext context,
                                  UserManager<ApplicationUser> userManager,
                                  IEmailService emailService)
        {
            _context = context;
            _userManager = userManager;
            _emailService = emailService;
        }

        // 🟢 INDEX: Saare teachers ki list
        public async Task<IActionResult> Index()
        {
            var teachers = await _context.Teachers.Include(t => t.User).ToListAsync();
            return View(teachers);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var teacher = await _context.Teachers.Include(t => t.User).FirstOrDefaultAsync(m => m.Id == id);
            return teacher == null ? NotFound() : View(teacher);
        }

        public IActionResult Create() => View();

        // 🟡 CREATE (POST): Validation logic add kar di gayi hai
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Teacher teacher, string Email, string Password, string FullName)
        {
            ModelState.Remove("User");
            ModelState.Remove("UserId");

            if (ModelState.IsValid)
            {
                // 1️⃣ Manual Check: Duplicate Email Validation
                var userExists = await _userManager.FindByEmailAsync(Email);
                if (userExists != null)
                {
                    ModelState.AddModelError("Email", "Mustafa yar, ye Teacher Email pehle se maujood hai.");
                    return View(teacher);
                }

                // 2️⃣ Identity User taiyar karna
                var user = new ApplicationUser { UserName = Email, Email = Email, FullName = FullName };

                // 3️⃣ Identity Create: Yahan Special Char aur Password length check hogi
                var result = await _userManager.CreateAsync(user, Password);

                if (result.Succeeded)
                {
                    await _userManager.AddToRoleAsync(user, "Teacher");

                    teacher.UserId = user.Id;
                    _context.Add(teacher);
                    await _context.SaveChangesAsync();

                    // Welcome Email Logic (Safe execution)
                    try
                    {
                        string subject = "Welcome to SMS Faculty - " + FullName;
                        string body = $"<h3>Hello {FullName},</h3><p>Your faculty account for <b>{teacher.Department}</b> is ready.</p>";
                        await _emailService.SendEmailAsync(Email, subject, body);
                    }
                    catch { /* Email fail ho toh error na aaye */ }

                    return RedirectToAction(nameof(Index));
                }

                // 4️⃣ Identity Errors: Agar password requirements puri na hon
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }
            return View(teacher);
        }

        // 🟠 EDIT: Profile update logic
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var teacher = await _context.Teachers.Include(t => t.User).FirstOrDefaultAsync(t => t.Id == id);
            return teacher == null ? NotFound() : View(teacher);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Teacher teacher, string FullName)
        {
            if (id != teacher.Id) return NotFound();
            ModelState.Remove("User"); // Validation error se bachne ke liye

            if (ModelState.IsValid)
            {
                var existingTeacher = await _context.Teachers.Include(t => t.User).FirstOrDefaultAsync(t => t.Id == id);
                if (existingTeacher != null)
                {
                    existingTeacher.User.FullName = FullName; // Name update
                    existingTeacher.Department = teacher.Department;
                    existingTeacher.Designation = teacher.Designation; // Ab error nahi aayega

                    _context.Update(existingTeacher);
                    await _context.SaveChangesAsync(); // 👈 Ye line data save karegi
                }
                return RedirectToAction(nameof(Index));
            }
            return View(teacher);
        }
        // 🔴 DELETE: User account ke sath delete karna
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var teacher = await _context.Teachers.Include(t => t.User).FirstOrDefaultAsync(t => t.Id == id);
            if (teacher != null)
            {
                if (teacher.User != null)
                {
                    await _userManager.DeleteAsync(teacher.User);
                }
                _context.Teachers.Remove(teacher);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        private bool TeacherExists(int id) => _context.Teachers.Any(e => e.Id == id);
    }
}