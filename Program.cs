using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SMS.Data;
using SMS.Models;
using SMS.Models.Entities;
using SMS.Services;
using Rotativa.AspNetCore;
using Microsoft.AspNetCore.Authentication.JwtBearer; // Required
using Microsoft.IdentityModel.Tokens; // Required
using System.Text; // Required

var builder = WebApplication.CreateBuilder(args);

// 1. Connection String Setup
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

// 2. Register DbContext
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

// Add services
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));
builder.Services.AddTransient<IEmailService, EmailService>();

// 3. 🔐 Register Identity with Updated Validations
builder.Services.AddDefaultIdentity<ApplicationUser>(options => {
    options.SignIn.RequireConfirmedAccount = false;
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = 6;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<ApplicationDbContext>();

// --- 🌟 START JWT TOKENIZATION UPDATE 🌟 ---

// Define the Secret Key (This must match your Login Controller)
var jwtSecretKey = "Your_Very_Secret_Key_SQL_TITANS_2026_NMIES_SYSTEM";
var key = Encoding.ASCII.GetBytes(jwtSecretKey);

builder.Services.AddAuthentication()
    .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
    {
        options.RequireHttpsMetadata = false;
        options.SaveToken = true;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(key),
            ValidateIssuer = false, // Set to true if you have a specific issuer
            ValidateAudience = false,
            ClockSkew = TimeSpan.Zero
        };
    });

// --- 🌟 END JWT TOKENIZATION UPDATE 🌟 ---

builder.Services.AddControllersWithViews();

var app = builder.Build();

// ✨ Rotativa Setup
IWebHostEnvironment env = app.Environment;
RotativaConfiguration.Setup(env.WebRootPath, "Rotativa");

// 4. Data Seeding Logic
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        await DbInitializer.SeedRolesAndAdminAsync(services);
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred while seeding the database.");
    }
}

// 5. Middleware Pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// 6. Authentication & Authorization (Order is Critical)
app.UseAuthentication();
app.UseAuthorization();

// 7. Routes
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}"); // Changed Dashboard to Home for your new structure

app.MapRazorPages();

app.Run();