using System.Security.Claims;
using HotelApp.Core.Enums;
using HotelApp.Core.Interfaces;
using HotelApp.Core.Models;
using HotelApp.Web.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelApp.Web.Controllers;

public class AccountController : Controller
{
    private readonly IAuthService _authService;

    public AccountController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var (success, message, client) = _authService.AuthentifierClient(model.Email, model.Password);
        if (!success || client is null)
        {
            ModelState.AddModelError(string.Empty, message);
            return View(model);
        }

        await SignInClientAsync(client, model.RememberMe);
        TempData["SuccessMessage"] = $"Bienvenue {client.Prenom} !";

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return Redirect(model.ReturnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Register(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new RegisterViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var (success, message, client) = _authService.InscrireClient(
            model.Nom,
            model.Prenom,
            model.Email,
            model.Password,
            model.Telephone,
            model.Adresse,
            model.CinPasseport);

        if (!success || client is null)
        {
            ModelState.AddModelError(string.Empty, message);
            return View(model);
        }

        await SignInClientAsync(client, isPersistent: false);
        TempData["SuccessMessage"] = "Votre compte client a été créé avec succès !";

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return Redirect(model.ReturnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["SuccessMessage"] = "Vous avez été déconnecté.";
        return RedirectToAction("Index", "Home");
    }

    [Authorize(Roles = RoleUtilisateur.Client)]
    [HttpGet]
    public IActionResult Profile()
    {
        var clientId = GetCurrentClientId();
        var client = _authService.GetClientById(clientId);
        if (client is null)
        {
            return RedirectToAction(nameof(Login));
        }

        var vm = new ProfileViewModel
        {
            Nom = client.Nom,
            Prenom = client.Prenom,
            Email = client.Email,
            Telephone = client.Telephone,
            Adresse = client.Adresse,
            CinPasseport = client.CinPasseport
        };

        return View(vm);
    }

    [Authorize(Roles = RoleUtilisateur.Client)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Profile(ProfileViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var clientId = GetCurrentClientId();
        var result = _authService.MettreAJourProfil(
            clientId,
            model.Nom,
            model.Prenom,
            model.Telephone,
            model.Adresse,
            model.CinPasseport);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            return View(model);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Profile));
    }

    [HttpGet]
    public IActionResult AccessDenied() => View();

    private async Task SignInClientAsync(Client client, bool isPersistent)
    {
        // Polymorphisme : utilisation de client.GetRole() et client.NomComplet
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, client.Id.ToString()),
            new(ClaimTypes.Name, client.NomComplet),
            new(ClaimTypes.Email, client.Email),
            new(ClaimTypes.Role, client.GetRole())
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties { IsPersistent = isPersistent });
    }

    private int GetCurrentClientId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(raw, out var id) ? id : 0;
    }
}
