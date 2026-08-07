using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using ElsewedyQRCodeApp.Data;
using ElsewedyQRCodeApp.Models;
using ElsewedyQRCodeApp.Services;

namespace ElsewedyQRCodeApp.Controllers
{
    public class AccountController : Controller
    {
        private const int MaxFailedAttempts = 5;
        private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

        private readonly AppDbContext _context;

        public AccountController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Employees");
            }

            ViewData["ReturnUrl"] = returnUrl;
            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            ViewData["ReturnUrl"] = model.ReturnUrl;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var normalizedUsername = model.Username.Trim().ToLowerInvariant();

            var account = await _context.Users
                .FirstOrDefaultAsync(u => u.Username.ToLower() == normalizedUsername);

            if (account == null)
            {
                ViewBag.Error = "No account found with that email. Please create an account first.";
                return View(model);
            }

            if (account.LockoutEnd.HasValue && account.LockoutEnd.Value > DateTime.UtcNow)
            {
                var minutesLeft = Math.Max(1, (int)Math.Ceiling((account.LockoutEnd.Value - DateTime.UtcNow).TotalMinutes));
                ViewBag.Error = $"This account is temporarily locked after repeated failed attempts. Please try again in {minutesLeft} minute(s).";
                return View(model);
            }

            if (!PasswordHasher.Verify(model.Password, account.PasswordHash))
            {
                account.FailedLoginAttempts++;
                if (account.FailedLoginAttempts >= MaxFailedAttempts)
                {
                    account.LockoutEnd = DateTime.UtcNow.Add(LockoutDuration);
                    account.FailedLoginAttempts = 0;
                }
                await _context.SaveChangesAsync();

                ViewBag.Error = "Invalid email or password.";
                return View(model);
            }

            account.FailedLoginAttempts = 0;
            account.LockoutEnd = null;
            await _context.SaveChangesAsync();

            await SignInUserAsync(account.Username, account.Role);

            if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            {
                return Redirect(model.ReturnUrl);
            }

            return RedirectToAction("Index", "Employees");
        }

        [HttpGet]
        public IActionResult Register(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Employees");
            }

            ViewData["ReturnUrl"] = returnUrl;
            return View(new RegisterViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var username = model.Username.Trim();
            var normalizedUsername = username.ToLowerInvariant();

            var exists = await _context.Users
                .AnyAsync(u => u.Username.ToLower() == normalizedUsername);

            if (exists)
            {
                ModelState.AddModelError(nameof(model.Username), "An account with this email already exists. Try logging in instead.");
                return View(model);
            }

            var account = new User
            {
                Username = username,
                PasswordHash = PasswordHasher.Hash(model.Password),
                Role = "Employee"
            };

            _context.Users.Add(account);
            await _context.SaveChangesAsync();

            await SignInUserAsync(account.Username, account.Role);

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Create", "Employees");
        }

        private async Task SignInUserAsync(string username, string role)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, username),
                new Claim(ClaimTypes.Name, username),
                new Claim(ClaimTypes.Role, role)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                new AuthenticationProperties { IsPersistent = true });
        }

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }

        public IActionResult AccessDenied()
        {
            return View();
        }

        [Authorize]
        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View(new ChangePasswordViewModel());
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var username = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var account = await _context.Users
                .FirstOrDefaultAsync(u => u.Username.ToLower() == username!.ToLower());

            if (account == null)
            {
                ModelState.AddModelError(string.Empty, "No registered account was found for your session. Please log in again.");
                return View(model);
            }

            if (!PasswordHasher.Verify(model.CurrentPassword, account.PasswordHash))
            {
                ModelState.AddModelError(nameof(model.CurrentPassword), "Current password is incorrect.");
                return View(model);
            }

            account.PasswordHash = PasswordHasher.Hash(model.NewPassword);
            await _context.SaveChangesAsync();

            ViewBag.Message = "Your password has been updated successfully.";
            return View(new ChangePasswordViewModel());
        }
    }
}
