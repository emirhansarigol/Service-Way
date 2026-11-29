using Application.DTOs;
using Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace RepairSystem.Controllers;

public class AccountController : Controller
{
    private readonly SignInManager<AppUser> _signInManager;
    private readonly UserManager<AppUser> _userManager; // 🚀 YENİ EKLENDİ

    // Constructor'a UserManager'ı da ekledik
    public AccountController(SignInManager<AppUser> signInManager, UserManager<AppUser> userManager)
    {
        _signInManager = signInManager;
        _userManager = userManager;
    }

    [HttpGet]
    [Route("admin")]
    public IActionResult Login()
    {
        return View();
    }

    [HttpPost]
    [Route("admin")]
    public async Task<IActionResult> Login(string email, string password)
    {
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            return View();

        // 3. parametre (isPersistent) "Beni Hatırla" içindir, 4. parametre (lockoutOnFailure) yanlış şifrede hesabı kilitler.
        var result = await _signInManager.PasswordSignInAsync(email, password, false, false);

        if (result.Succeeded)
        {
            // 🚀 GİRİŞ YAPAN KULLANICIYI VERİTABANINDAN BULUYORUZ
            var user = await _userManager.FindByEmailAsync(email);
            
            if (user != null)
            {
                // KULLANICININ ROLLERİNİ ÇEKİYORUZ
                var roles = await _userManager.GetRolesAsync(user);

                // 1. EĞER GİREN KİŞİ PATRONSA (SUPERADMIN) -> YÖNETİM PANELİNE GİT
                if (roles.Contains("SuperAdmin"))
                {
                    return RedirectToAction("Index", "SuperAdmin");
                }
                
                // 2. EĞER GİREN KİŞİ USTAYSA (MECHANIC) -> USTA PANELİNE GİT
                if (roles.Contains("Mechanic"))
                {
                    return RedirectToAction("Dashboard", "Mechanic");
                }
            }

            // Hiçbir rolü yoksa güvenlik amaçlı ana sayfaya şutla
            return RedirectToAction("Index", "Home");
        }

        ModelState.AddModelError("", "E-posta veya şifre hatalı.");
        return View();
    }

    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }
}