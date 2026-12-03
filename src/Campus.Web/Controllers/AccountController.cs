using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Campus.Web.Models;
using Campus.Web.ViewModels;

namespace Campus.Web.Controllers;

public sealed class AccountController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ILogger<AccountController> logger) : Controller
{
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register() => View(new RegisterViewModel());

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var email = model.Email.Trim();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FirstName = model.FirstName.Trim(),
            LastName = model.LastName.Trim()
        };
        var result = await userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            logger.LogInformation("Registration was rejected by ASP.NET Core Identity.");
            foreach (var error in result.Errors)
            {
                var message = error.Code switch
                {
                    "DuplicateUserName" or "DuplicateEmail" => "Бұл email әлдеқашан тіркелген.",
                    "PasswordTooShort" => "Құпиясөз кемінде 8 таңба болуы керек.",
                    "PasswordRequiresDigit" => "Құпиясөзде сан болуы керек.",
                    "PasswordRequiresUpper" => "Құпиясөзде бас әріп болуы керек.",
                    "PasswordRequiresLower" => "Құпиясөзде кіші әріп болуы керек.",
                    _ => "Тіркелу деректерін тексеріп, қайта көріңіз."
                };
                ModelState.AddModelError(error.Code.StartsWith("Duplicate", StringComparison.Ordinal) ? nameof(model.Email) : nameof(model.Password), message);
            }
            return View(model);
        }

        var roleResult = await userManager.AddToRoleAsync(user, "Student");
        if (!roleResult.Succeeded)
        {
            var deleteResult = await userManager.DeleteAsync(user);
            if (deleteResult.Succeeded)
            {
                logger.LogError("The default Student role could not be assigned; the new account {UserId} was rolled back. Role errors: {Errors}",
                    user.Id, string.Join(", ", roleResult.Errors.Select(error => error.Code)));
                ModelState.AddModelError(string.Empty, "Тіркелу кезінде қате болды. Қайталап көріңіз.");
            }
            else
            {
                logger.LogCritical("The default Student role could not be assigned and rollback failed for account {UserId}. Role errors: {RoleErrors}. Delete errors: {DeleteErrors}",
                    user.Id,
                    string.Join(", ", roleResult.Errors.Select(error => error.Code)),
                    string.Join(", ", deleteResult.Errors.Select(error => error.Code)));
                ModelState.AddModelError(string.Empty, "Аккаунтты аяқтау мүмкін болмады. Қолдау қызметіне хабарласыңыз.");
            }
            return View(model);
        }

        return RedirectToAction("Login", new { registered = true });
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null, bool registered = false)
    {
        ViewData["Registered"] = registered;
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var result = await signInManager.PasswordSignInAsync(model.Email.Trim(), model.Password,
            model.RememberMe, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl)) return LocalRedirect(model.ReturnUrl);
            return RedirectToAction("Dashboard", "Home");
        }
        logger.LogWarning("A sign-in attempt failed.");
        ModelState.AddModelError(string.Empty, result.IsLockedOut
            ? "Аккаунт уақытша бұғатталды. Кейінірек қайталап көріңіз."
            : "Email немесе құпиясөз қате.");
        return View(model);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied() => View();
}
