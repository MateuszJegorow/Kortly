using Kortly.Data;
using Kortly.Models;
using Kortly.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Kortly.Controllers;

public class AccountController(
    UserManager<AppUser> users, SignInManager<AppUser> signIn, ApplicationDbContext db) : Controller
{
    [HttpGet]
    public IActionResult Login(string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await users.FindByEmailAsync(model.Email.Trim());
        var result = user is null
            ? Microsoft.AspNetCore.Identity.SignInResult.Failed
            : await signIn.PasswordSignInAsync(user, model.Password, model.RememberMe, lockoutOnFailure: true);

        if (!result.Succeeded)
        {
            ModelState.AddModelError("", result.IsLockedOut
                ? "Zbyt wiele nieudanych prób logowania. Spróbuj ponownie za kilka minut."
                : "Nieprawidłowy adres e-mail lub hasło.");
            return View(model);
        }

        if (Url.IsLocalUrl(model.ReturnUrl)) return LocalRedirect(model.ReturnUrl);
        if (await users.IsInRoleAsync(user!, "Admin"))
            return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Register(string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");
        return View(new RegisterViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var email = model.Email.Trim();
        var user = new AppUser { UserName = email, Email = email, FullName = model.FullName.Trim() };
        await using var transaction = await db.Database.BeginTransactionAsync();
        var result = await users.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            if (result.Errors.Any(e => e.Code.StartsWith("Password")))
                ModelState.AddModelError(nameof(model.Password), "Hasło musi zawierać małą i wielką literę oraz cyfrę.");
            else if (result.Errors.Any(e => e.Code.StartsWith("Duplicate")))
                ModelState.AddModelError(nameof(model.Email), "Konto z takim adresem już istnieje.");
            else
                ModelState.AddModelError(nameof(model.Email), "Sprawdź poprawność adresu e-mail.");
            return View(model);
        }

        if (!(await users.AddToRoleAsync(user, "User")).Succeeded)
        {
            ModelState.AddModelError("", "Nie udało się utworzyć konta. Spróbuj ponownie.");
            return View(model);
        }

        await transaction.CommitAsync();
        await signIn.SignInAsync(user, isPersistent: false);
        TempData["Success"] = "Konto zostało utworzone.";
        return Url.IsLocalUrl(model.ReturnUrl)
            ? LocalRedirect(model.ReturnUrl)
            : RedirectToAction("Index", "Home");
    }

    [Authorize, HttpPost]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult AccessDenied()
    {
        TempData["Error"] = "Nie masz uprawnień do tej strony.";
        return RedirectToAction("Index", "Home");
    }
}
