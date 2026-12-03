using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Campus.Web.Models;

namespace Campus.Web.Controllers;

[Authorize(Roles = "Admin")]
public sealed class AdminController(UserManager<ApplicationUser> userManager, ILogger<AdminController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Students()
    {
        var students = await userManager.GetUsersInRoleAsync("Student");
        var admins = await userManager.GetUsersInRoleAsync("Admin");
        var adminIds = admins.Select(x => x.Id).ToHashSet(StringComparer.Ordinal);
        return View(students.Where(x => !adminIds.Contains(x.Id)).OrderBy(x => x.LastName).ThenBy(x => x.FirstName).ToList());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteStudent(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return BadRequest();
        var student = await userManager.FindByIdAsync(id);
        if (student is null || !await userManager.IsInRoleAsync(student, "Student") || await userManager.IsInRoleAsync(student, "Admin")) return NotFound();
        var result = await userManager.DeleteAsync(student);
        if (!result.Succeeded)
        {
            logger.LogError("Could not delete student account {UserId}.", student.Id);
            TempData["Error"] = "Студентті жою мүмкін болмады.";
        }
        else
        {
            TempData["Success"] = "Студент аккаунты жойылды.";
        }
        return RedirectToAction(nameof(Students));
    }
}
