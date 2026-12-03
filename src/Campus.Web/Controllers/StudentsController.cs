using System.ComponentModel.DataAnnotations;
using Campus.Web.Data;
using Campus.Web.Models;
using Campus.Web.Services;
using Campus.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Campus.Web.Controllers;

public sealed class StudentsController(ApplicationDbContext db, AvatarStore avatars, ILogger<StudentsController> logger) : Controller
{
    public async Task<IActionResult> Index(string? searchString, int pageNumber = 1)
    {
        const int pageSize = 5;
        var term = searchString?.Trim() ?? "";
        var query = db.Students.AsNoTracking();
        if (term.Length > 0)
            query = query.Where(s => s.FirstName.Contains(term) || s.LastName.Contains(term) || s.Specialty.Contains(term));
        var count = await query.CountAsync();
        int pages = (int)Math.Ceiling(count / (double)pageSize);
        int page = Math.Clamp(pageNumber, 1, Math.Max(1, pages));
        var rows = await query.OrderBy(s => s.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return View(new StudentList(rows, term, page, pages, count));
    }

    public async Task<IActionResult> Details(int id)
    {
        var student = await db.Students.AsNoTracking().SingleOrDefaultAsync(s => s.Id == id);
        return student == null ? NotFound() : View(student);
    }

    public async Task<IActionResult> Avatar(int id)
    {
        var path = await db.Students.Where(s => s.Id == id).Select(s => s.ProfileImagePath).SingleOrDefaultAsync();
        var image = avatars.Open(path);
        Response.Headers.XContentTypeOptions = "nosniff";
        return image is null ? NotFound() : File(image.Value.Content, image.Value.ContentType);
    }

    [Authorize(Roles = "Admin")]
    public IActionResult Create() => View("Form", new StudentForm());

    [Authorize(Roles = "Admin"), HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Create(StudentForm model) => Save(null, model);

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id)
    {
        var student = await db.Students.FindAsync(id);
        return student is null ? NotFound() : View("Form", new StudentForm {
            FirstName = student.FirstName, LastName = student.LastName,
            Specialty = student.Specialty, Revision = student.Revision });
    }

    [Authorize(Roles = "Admin"), HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Edit(int id, StudentForm model) => Save(id, model);

    private async Task<IActionResult> Save(int? id, StudentForm model)
    {
        if (!ModelState.IsValid) return View("Form", model);
        var student = id.HasValue ? await db.Students.FindAsync(id.Value) :
            new Student { FirstName = "", LastName = "", Specialty = "" };
        if (student == null) return NotFound();
        var previous = student.ProfileImagePath;
        string? uploaded = null;
        try
        {
            if (model.Avatar != null)
                student.ProfileImagePath = uploaded = await avatars.SaveAsync(model.Avatar);
            if (id.HasValue)
                db.Entry(student).Property(s => s.Revision).OriginalValue = model.Revision;
            else db.Add(student);
            student.Revision = Guid.NewGuid();
            student.FirstName = model.FirstName.Trim();
            student.LastName = model.LastName.Trim();
            student.Specialty = model.Specialty.Trim();
            await db.SaveChangesAsync();
        }
        catch (ValidationException ex)
        {
            ModelState.AddModelError(nameof(model.Avatar), ex.Message);
            return View("Form", model);
        }
        catch (DbUpdateConcurrencyException)
        {
            RemoveAvatar(uploaded);
            return Conflict("Жазба өзгертілген. Бетті жаңартыңыз.");
        }
        catch
        {
            RemoveAvatar(uploaded);
            throw;
        }
        if (uploaded != null) RemoveAvatar(previous);
        return RedirectToAction(nameof(Details), new { id = student.Id });
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var student = await db.Students.FindAsync(id);
        return student == null ? NotFound() : View(student);
    }

    [Authorize(Roles = "Admin"), HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmDelete(int id, Guid revision)
    {
        var student = await db.Students.FindAsync(id);
        if (student == null) return NotFound();
        db.Entry(student).Property(s => s.Revision).OriginalValue = revision;
        db.Remove(student);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { return Conflict("Жазба өзгертілген. Бетті жаңартыңыз."); }
        RemoveAvatar(student.ProfileImagePath);
        return RedirectToAction(nameof(Index));
    }

    private void RemoveAvatar(string? path)
    {
        try { avatars.Delete(path); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        { logger.LogWarning("Студенттің ескі суретін жою мүмкін болмады."); }
    }
}