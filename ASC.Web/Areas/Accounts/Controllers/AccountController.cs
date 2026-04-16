using ASC.Model.BaseTypes;
using ASC.Utilities;
using ASC.Web.Areas.Accounts.Models;
using ASC.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace ASC.Web.Areas.Accounts.Controllers
{
    [Authorize]
    [Area("Accounts")]
    public class AccountController : Controller
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IEmailSender _emailSender;
        private readonly SignInManager<IdentityUser> _signInManager; // ✅ thêm cho đúng

        public AccountController(
            UserManager<IdentityUser> userManager,
            IEmailSender emailSender,
            SignInManager<IdentityUser> signInManager) // ✅ thêm vào constructor
        {
            _userManager = userManager;
            _emailSender = emailSender;
            _signInManager = signInManager;
        }

        // ================= GET =================
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> ServiceEngineers()
        {
            var serviceEngineers = await _userManager
                .GetUsersInRoleAsync(Roles.Engineer.ToString());

            try
            {
                HttpContext?.Session?.SetString(
                    "ServiceEngineers",
                    JsonSerializer.Serialize(serviceEngineers)
                );
            }
            catch { }

            return View(new ServiceEngineerViewModel
            {
                ServiceEngineers = serviceEngineers?.ToList() ?? new List<IdentityUser>(),
                Registration = new ServiceEngineerRegistrationViewModel { IsEdit = false }
            });
        }

        // ================= POST =================
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ServiceEngineers(ServiceEngineerViewModel serviceEngineer)
        {
            serviceEngineer ??= new ServiceEngineerViewModel();
            serviceEngineer.Registration ??= new ServiceEngineerRegistrationViewModel();

            try
            {
                var data = HttpContext?.Session?.GetString("ServiceEngineers");

                serviceEngineer.ServiceEngineers = string.IsNullOrEmpty(data)
                    ? new List<IdentityUser>()
                    : JsonSerializer.Deserialize<List<IdentityUser>>(data) ?? new List<IdentityUser>();
            }
            catch
            {
                serviceEngineer.ServiceEngineers = new List<IdentityUser>();
            }

            if (!ModelState.IsValid)
                return View(serviceEngineer);

            if (string.IsNullOrEmpty(serviceEngineer.Registration.Email))
            {
                ModelState.AddModelError("", "Email is required");
                return View(serviceEngineer);
            }

            if (!serviceEngineer.Registration.IsEdit &&
                string.IsNullOrEmpty(serviceEngineer.Registration.Password))
            {
                ModelState.AddModelError("", "Password is required");
                return View(serviceEngineer);
            }

            if (serviceEngineer.Registration.IsEdit)
            {
                var user = await _userManager.FindByEmailAsync(serviceEngineer.Registration.Email);

                if (user == null)
                {
                    ModelState.AddModelError("", "User not found");
                    return View(serviceEngineer);
                }

                user.UserName = serviceEngineer.Registration.UserName;

                var result = await _userManager.UpdateAsync(user);
                if (!result.Succeeded)
                {
                    foreach (var e in result.Errors)
                        ModelState.AddModelError("", e.Description);

                    return View(serviceEngineer);
                }

                if (!string.IsNullOrEmpty(serviceEngineer.Registration.Password))
                {
                    var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                    var passwordResult = await _userManager.ResetPasswordAsync(
                        user, token, serviceEngineer.Registration.Password);

                    if (!passwordResult.Succeeded)
                    {
                        foreach (var e in passwordResult.Errors)
                            ModelState.AddModelError("", e.Description);

                        return View(serviceEngineer);
                    }
                }

                var claims = await _userManager.GetClaimsAsync(user);
                var oldClaims = claims.Where(x => x.Type == "IsActive").ToList();

                foreach (var c in oldClaims)
                    await _userManager.RemoveClaimAsync(user, c);

                await _userManager.AddClaimAsync(user,
                    new System.Security.Claims.Claim("IsActive",
                        serviceEngineer.Registration.IsActive.ToString()));
            }
            else
            {
                var user = new IdentityUser
                {
                    UserName = serviceEngineer.Registration.UserName,
                    Email = serviceEngineer.Registration.Email,
                    EmailConfirmed = true
                };

                var result = await _userManager.CreateAsync(
                    user,
                    serviceEngineer.Registration.Password
                );

                if (!result.Succeeded)
                {
                    foreach (var e in result.Errors)
                        ModelState.AddModelError("", e.Description);

                    return View(serviceEngineer);
                }

                await _userManager.AddToRoleAsync(user, Roles.Engineer.ToString());

                await _userManager.AddClaimAsync(user,
                    new System.Security.Claims.Claim("IsActive",
                        serviceEngineer.Registration.IsActive.ToString()));
            }

            try
            {
                if (serviceEngineer.Registration.IsActive)
                {
                    await _emailSender.SendEmailAsync(
                        serviceEngineer.Registration.Email,
                        "Account Created/Updated",
                        $"Email: {serviceEngineer.Registration.Email}\nPassword: {serviceEngineer.Registration.Password}"
                    );
                }
                else
                {
                    await _emailSender.SendEmailAsync(
                        serviceEngineer.Registration.Email,
                        "Account Deactivated",
                        "Your account has been deactivated."
                    );
                }
            }
            catch { }

            return RedirectToAction(nameof(ServiceEngineers));
        }

        // ================= CUSTOMERS =================
        [HttpGet]
        public async Task<IActionResult> Customers()
        {
            var customers = await _userManager.GetUsersInRoleAsync(Roles.User.ToString());

            HttpContext.Session.SetSession("Customers", customers);

            return View(new CustomerViewModel
            {
                Customers = customers == null ? null : customers.ToList(),
                Registration = new CustomerRegistrationViewModel() { IsEdit = false }
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Customers(CustomerViewModel customer)
        {
            customer.Customers = HttpContext.Session.GetSession<List<IdentityUser>>("Customers");

            if (!ModelState.IsValid)
                return View(customer);

            if (customer.Registration.IsEdit)
            {
                var user = await _userManager.FindByEmailAsync(customer.Registration.Email);
                var identity = await _userManager.GetClaimsAsync(user);
                var isActiveClaim = identity.SingleOrDefault(p => p.Type == "IsActive");

                await _userManager.RemoveClaimAsync(
                    user,
                    new System.Security.Claims.Claim(isActiveClaim.Type, isActiveClaim.Value)
                );

                await _userManager.AddClaimAsync(
                    user,
                    new System.Security.Claims.Claim(isActiveClaim.Type, customer.Registration.IsActive.ToString())
                );
            }

            if (customer.Registration.IsActive)
            {
                await _emailSender.SendEmailAsync(
                    customer.Registration.Email,
                    "Account Modified",
                    $"Your account has been activated, Email: {customer.Registration.Email}"
                );
            }
            else
            {
                await _emailSender.SendEmailAsync(
                    customer.Registration.Email,
                    "Account Deactivated",
                    $"Your account has been deactivated."
                );
            }

            return RedirectToAction("Customers");
        }

        // ================= PROFILE =================
        [HttpGet]
        public IActionResult Profile()
        {
            var user = HttpContext.User.GetCurrentUserDetails();
            return View(new ProfileModel() { UserName = user.Name });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(ProfileModel profile)
        {
            if (!ModelState.IsValid)
            {
                return View(profile); // ✅ fix
            }

            var user = await _userManager.FindByEmailAsync(
                HttpContext.User.GetCurrentUserDetails().Email
            );

            user.UserName = profile.UserName;

            IdentityResult result = await _userManager.UpdateAsync(user);

            if (!result.Succeeded)
            {
                result.Errors.ToList().ForEach(p =>
                    ModelState.AddModelError("", p.Description)
                );

                return View(profile); // ✅ fix
            }

            await _signInManager.RefreshSignInAsync(user);

            return RedirectToAction("Dashboard", "Dashboard", new { area = "ServiceRequests" });
        }
    }
}