using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Campus.Web.Data;
using Campus.Web.Models;

var builder = WebApplication.CreateBuilder(args.Where(a => a != "--prepare" && a != "--demo").ToArray());
builder.Services.AddControllersWithViews();
builder.Services.AddScoped<Campus.Web.Services.AvatarStore>();
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=campus.db";
builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connectionString));
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireNonAlphanumeric = false;
        options.User.RequireUniqueEmail = true;
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.SlidingExpiration = true;
});

var app = builder.Build();
bool prepare = args.Contains("--prepare");
if (prepare || app.Environment.IsEnvironment("Testing") || app.Environment.IsDevelopment())
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.MigrateAsync();
    await IdentitySeeder.SeedAsync(app.Services, app.Configuration);
    if (prepare && args.Contains("--demo")) await DemoStudents.SeedAsync(db);
}
if (prepare) return;

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}").WithStaticAssets();
app.Run();

public partial class Program;
