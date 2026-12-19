using BookStore.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BookStore.Web.Controllers;

// Lab 6 B: rejestracja, logowanie, wylogowanie (ASP.NET Core Identity)
public class AccountController : Controller
{
    private readonly UserManager<IdentityUser> _users;
    private readonly SignInManager<IdentityUser> _signIn;

    public AccountController(UserManager<IdentityUser> users, SignInManager<IdentityUser> signIn)
    {
        _users = users;
        _signIn = signIn;
    }

    [HttpGet]
    public IActionResult Register() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var user = new IdentityUser { UserName = vm.Email, Email = vm.Email };
        var result = await _users.CreateAsync(user, vm.Password);   // hasło zapisywane jako skrót PBKDF2
        if (result.Succeeded)
        {
            await _signIn.SignInAsync(user, isPersistent: false);
            return RedirectToAction("Index", "Book");
        }

        foreach (var e in result.Errors)                            // komunikaty Identity (np. za krótkie hasło)
            ModelState.AddModelError("", e.Description);
        return View(vm);
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel vm, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid) return View(vm);
        var r = await _signIn.PasswordSignInAsync(vm.Email, vm.Password, vm.RememberMe, lockoutOnFailure: true);
        if (r.Succeeded)
            return Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl!) : RedirectToAction("Index", "Book");   // zabezpieczenie przed open redirect
        ModelState.AddModelError("", r.IsLockedOut ? "Konto zablokowane." : "Nieprawidłowy e-mail lub hasło.");
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signIn.SignOutAsync();
        return RedirectToAction("Index", "Book");
    }

    [HttpGet]
    public IActionResult AccessDenied() => View();

    // Lab 6 zadanie 1: zmiana hasła zalogowanego użytkownika
    [Authorize, HttpGet]
    public IActionResult Manage() => View();

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Manage(ChangePasswordViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        var result = await _users.ChangePasswordAsync(user, vm.OldPassword, vm.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors)                        // np. złe obecne hasło, za słabe nowe
                ModelState.AddModelError("", e.Description);
            return View(vm);
        }

        await _signIn.RefreshSignInAsync(user);                     // nowe ciasteczko (zmienił się SecurityStamp)
        TempData["Success"] = "Hasło zostało zmienione.";
        return RedirectToAction(nameof(Manage));
    }
}
