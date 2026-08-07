using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using ElsewedyQRCodeApp.Data;
using ElsewedyQRCodeApp.Models;
using ElsewedyQRCodeApp.Services;

namespace ElsewedyQRCodeApp.Controllers
{
    [Authorize] // Locks the entire controller so only logged-in users can access it
    public class EmployeesController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IQRCodeService _qrCodeService;

        public EmployeesController(AppDbContext context, IQRCodeService qrCodeService)
        {
            _context = context;
            _qrCodeService = qrCodeService;
        }

        // 1. INDEX: Admin sees ALL employees; Regular employee sees only THEIR OWN badges
        public async Task<IActionResult> Index()
        {
            if (User.IsInRole("Admin"))
            {
                return View(await _context.ExternalEmployees
                    .Include(e => e.PhoneNumbers)
                    .ToListAsync());
            }

            var currentUsername = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var myProfile = await _context.ExternalEmployees
                .Include(e => e.PhoneNumbers)
                .Where(e => e.OwnerUsername == currentUsername)
                .ToListAsync();

            return View(myProfile);
        }

        // 2. DETAILS: View badge and QR code
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var employee = await _context.ExternalEmployees
                .Include(e => e.PhoneNumbers)
                .Include(e => e.ContactLinks)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (employee == null) return NotFound();

            // Security check: Deny if not Admin and not the Owner
            if (!User.IsInRole("Admin") && employee.OwnerUsername != User.FindFirstValue(ClaimTypes.NameIdentifier))
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            ViewBag.QrCodeImage = _qrCodeService.GenerateVCardQRCodeBase64(employee);

            return View(employee);
        }

        // 3. CREATE (GET)
        public IActionResult Create()
        {
            var employee = new ExternalEmployee();
            employee.PhoneNumbers.Add(new EmployeePhone());
            return View(employee);
        }

        // 4. CREATE (POST): Automatically tag the new QR badge with the logged-in user's username
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ExternalEmployee externalEmployee)
        {
            if (ModelState.IsValid)
            {
                externalEmployee.OwnerUsername = User.FindFirstValue(ClaimTypes.NameIdentifier);
                _context.Add(externalEmployee);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(externalEmployee);
        }

        // 5. EDIT (GET): Admin can edit anyone; Employees can only edit their own
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var employee = await _context.ExternalEmployees
                .Include(e => e.PhoneNumbers)
                .Include(e => e.ContactLinks)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (employee == null) return NotFound();

            // Security check: Deny if they are not Admin and not the Owner
            if (!User.IsInRole("Admin") && employee.OwnerUsername != User.FindFirstValue(ClaimTypes.NameIdentifier))
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            return View(employee);
        }

        // 6. EDIT (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ExternalEmployee externalEmployee)
        {
            if (id != externalEmployee.Id) return NotFound();

            // Load the tracked entity (with its child collections) so we can reconcile
            // additions/edits/removals instead of blindly overwriting the graph.
            var existingEmployee = await _context.ExternalEmployees
                .Include(e => e.PhoneNumbers)
                .Include(e => e.ContactLinks)
                .FirstOrDefaultAsync(e => e.Id == id);
            if (existingEmployee == null) return NotFound();

            if (!User.IsInRole("Admin") && existingEmployee.OwnerUsername != User.FindFirstValue(ClaimTypes.NameIdentifier))
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            if (ModelState.IsValid)
            {
                existingEmployee.FirstName = externalEmployee.FirstName;
                existingEmployee.MiddleName = externalEmployee.MiddleName;
                existingEmployee.LastName = externalEmployee.LastName;
                existingEmployee.Email = externalEmployee.Email;
                existingEmployee.JobTitle = externalEmployee.JobTitle;
                existingEmployee.WorkCountry = externalEmployee.WorkCountry;
                existingEmployee.CompanyAddress = externalEmployee.CompanyAddress;
                // OwnerUsername intentionally left untouched: ownership never changes via Edit.

                SyncPhoneNumbers(existingEmployee, externalEmployee.PhoneNumbers);
                SyncContactLinks(existingEmployee, externalEmployee.ContactLinks);

                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(externalEmployee);
        }

        // 7. DELETE (GET)
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var employee = await _context.ExternalEmployees
                .FirstOrDefaultAsync(m => m.Id == id);

            if (employee == null) return NotFound();

            if (!User.IsInRole("Admin") && employee.OwnerUsername != User.FindFirstValue(ClaimTypes.NameIdentifier))
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            return View(employee);
        }

        // 8. DELETE (POST)
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var employee = await _context.ExternalEmployees.FindAsync(id);
            if (employee != null)
            {
                if (!User.IsInRole("Admin") && employee.OwnerUsername != User.FindFirstValue(ClaimTypes.NameIdentifier))
                {
                    return RedirectToAction("AccessDenied", "Account");
                }

                _context.ExternalEmployees.Remove(employee);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        // Reconciles the tracked PhoneNumbers collection against the posted rows:
        // updates matches by Id, adds new rows (Id == 0), removes rows no longer posted.
        private static void SyncPhoneNumbers(ExternalEmployee tracked, List<EmployeePhone> posted)
        {
            var postedIds = posted.Where(p => p.Id != 0).Select(p => p.Id).ToHashSet();

            tracked.PhoneNumbers.RemoveAll(existing => !postedIds.Contains(existing.Id));

            foreach (var postedPhone in posted)
            {
                var match = tracked.PhoneNumbers.FirstOrDefault(p => p.Id == postedPhone.Id && postedPhone.Id != 0);
                if (match != null)
                {
                    match.Label = postedPhone.Label;
                    match.PhoneNumber = postedPhone.PhoneNumber;
                }
                else
                {
                    tracked.PhoneNumbers.Add(new EmployeePhone
                    {
                        Label = postedPhone.Label,
                        PhoneNumber = postedPhone.PhoneNumber
                    });
                }
            }
        }

        // Same reconciliation strategy as SyncPhoneNumbers, applied to ContactLinks.
        private static void SyncContactLinks(ExternalEmployee tracked, List<EmployeeContactLink> posted)
        {
            var postedIds = posted.Where(l => l.Id != 0).Select(l => l.Id).ToHashSet();

            tracked.ContactLinks.RemoveAll(existing => !postedIds.Contains(existing.Id));

            foreach (var postedLink in posted)
            {
                var match = tracked.ContactLinks.FirstOrDefault(l => l.Id == postedLink.Id && postedLink.Id != 0);
                if (match != null)
                {
                    match.Platform = postedLink.Platform;
                    match.UrlOrValue = postedLink.UrlOrValue;
                }
                else
                {
                    tracked.ContactLinks.Add(new EmployeeContactLink
                    {
                        Platform = postedLink.Platform,
                        UrlOrValue = postedLink.UrlOrValue
                    });
                }
            }
        }
    }
}