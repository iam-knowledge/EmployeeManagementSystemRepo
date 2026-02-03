using Employee_Management_System.Models;
using Employee_Management_System.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text.Encodings.Web;

namespace Employee_Management_System.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ILogger<AccountController> _logger;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IEmailSender _emailSender;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ILogger<AccountController> logger,
            RoleManager<IdentityRole> roleManager,
            IEmailSender emailSender)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _logger = logger;
            _roleManager = roleManager;
            _emailSender = emailSender;
        }

        // GET: Account/Login
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        // POST: Account/Login
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (ModelState.IsValid)
            {
                try
                {
                    // Find user by email
                    var user = await _userManager.FindByEmailAsync(model.Email);

                    if (user != null)
                    {
                        // Check if email is confirmed
                        if (!await _userManager.IsEmailConfirmedAsync(user))
                        {
                            // Generate email confirmation token
                            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                            var confirmationLink = Url.Action("ConfirmEmail", "Account",
                                new { userId = user.Id, token = token },
                                protocol: HttpContext.Request.Scheme);

                            ModelState.AddModelError(string.Empty,
                                "Email not confirmed. Please check your email for confirmation link. " +
                                $"<a href='{confirmationLink}'>Resend confirmation email</a>");

                            _logger.LogWarning("Login attempt for unconfirmed email: {Email}", model.Email);
                            return View(model);
                        }

                        // Check if account is active
                        if (!user.IsActive)
                        {
                            ModelState.AddModelError(string.Empty, "Your account has been deactivated. Please contact administrator.");
                            return View(model);
                        }

                        // Attempt to sign in user
                        var result = await _signInManager.PasswordSignInAsync(
                            model.Email,
                            model.Password,
                            model.RememberMe,
                            lockoutOnFailure: true);

                        if (result.Succeeded)
                        {
                            // Update last login time
                            user.LastLogin = DateTime.UtcNow;
                            await _userManager.UpdateAsync(user);

                            _logger.LogInformation("User {Email} logged in at {Time}",
                                model.Email, DateTime.UtcNow);

                            // Redirect to return URL or home
                            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                            {
                                return LocalRedirect(returnUrl);
                            }

                            return RedirectToAction("Index", "Home");
                        }
                        else if (result.IsLockedOut)
                        {
                            _logger.LogWarning("User {Email} account locked out", model.Email);
                            return RedirectToAction("Lockout");
                        }
                        else if (result.RequiresTwoFactor)
                        {
                            return RedirectToPage("./TwoFactorAuthentication", new { ReturnUrl = returnUrl, RememberMe = model.RememberMe });
                        }
                        else
                        {
                            ModelState.AddModelError(string.Empty, "Invalid login attempt.");
                        }
                    }
                    else
                    {
                        // User doesn't exist
                        ModelState.AddModelError(string.Empty, "Invalid login attempt.");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error during login for email {Email}", model.Email);
                    ModelState.AddModelError(string.Empty, "An error occurred during login.");
                }
            }

            return View(model);
        }

        // GET: Account/Register
        [AllowAnonymous]
        public IActionResult Register()
        {
            return View();
        }

        // POST: Account/Register
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    // Check if email already exists
                    var existingUser = await _userManager.FindByEmailAsync(model.Email);
                    if (existingUser != null)
                    {
                        ModelState.AddModelError("Email", "Email is already registered.");
                        return View(model);
                    }

                    // Create new user
                    var user = new ApplicationUser
                    {
                        UserName = model.Email,
                        Email = model.Email,
                        FirstName = model.FirstName,
                        LastName = model.LastName,
                        CreatedAt = DateTime.UtcNow,
                        IsActive = true,
                        EmailConfirmed = false // Email not confirmed initially
                    };

                    // Create the user
                    var result = await _userManager.CreateAsync(user, model.Password);

                    if (result.Succeeded)
                    {
                        _logger.LogInformation("New user registered with email {Email}", user.Email);

                        // Add default role (Employee) to the user
                        await AddUserToRoleAsync(user, "Employee");

                        // Generate email confirmation token
                        var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                        var confirmationLink = Url.Action("ConfirmEmail", "Account",
                            new { userId = user.Id, token = token },
                            protocol: HttpContext.Request.Scheme);

                        // Send confirmation email
                        await SendConfirmationEmailAsync(user, confirmationLink);

                        TempData["SuccessMessage"] = "Registration successful! Please check your email to confirm your account before logging in.";

                        return RedirectToAction("RegisterConfirmation", new { email = model.Email });
                    }

                    // Add Identity errors to ModelState
                    foreach (var error in result.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error during registration for email {Email}", model.Email);
                    ModelState.AddModelError(string.Empty, "An error occurred during registration.");
                }
            }

            return View(model);
        }

        // GET: Account/RegisterConfirmation
        [AllowAnonymous]
        public IActionResult RegisterConfirmation(string email)
        {
            ViewData["Email"] = email;
            return View();
        }

        // GET: Account/ConfirmEmail
        [AllowAnonymous]
        public async Task<IActionResult> ConfirmEmail(string userId, string token)
        {
            if (userId == null || token == null)
            {
                return RedirectToAction("Index", "Home");
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return NotFound($"Unable to load user with ID '{userId}'.");
            }

            var result = await _userManager.ConfirmEmailAsync(user, token);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Thank you for confirming your email. You can now login.";
                return View("ConfirmEmail");
            }

            ViewData["ErrorMessage"] = "Error confirming your email.";
            return View("ConfirmEmailError");
        }

        // GET: Account/ResendEmailConfirmation
        [AllowAnonymous]
        public IActionResult ResendEmailConfirmation()
        {
            return View();
        }

        // POST: Account/ResendEmailConfirmation
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResendEmailConfirmation(ResendEmailConfirmationViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                // Don't reveal that the user does not exist
                return RedirectToAction("ResendEmailConfirmationConfirmation");
            }

            // Check if email is already confirmed
            if (await _userManager.IsEmailConfirmedAsync(user))
            {
                TempData["InfoMessage"] = "Your email is already confirmed. You can login.";
                return RedirectToAction("Login");
            }

            // Generate new confirmation token
            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            var confirmationLink = Url.Action("ConfirmEmail", "Account",
                new { userId = user.Id, token = token },
                protocol: HttpContext.Request.Scheme);

            // Send confirmation email
            await SendConfirmationEmailAsync(user, confirmationLink);

            return RedirectToAction("ResendEmailConfirmationConfirmation");
        }

        // GET: Account/ResendEmailConfirmationConfirmation
        [AllowAnonymous]
        public IActionResult ResendEmailConfirmationConfirmation()
        {
            return View();
        }

        // GET: Account/Lockout
        [AllowAnonymous]
        public IActionResult Lockout()
        {
            return View();
        }

        // POST: Account/Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> Logout()
        {
            var userName = User.Identity?.Name;

            await _signInManager.SignOutAsync();

            _logger.LogInformation("User {UserName} logged out at {Time}",
                userName, DateTime.UtcNow);

            return RedirectToAction("Index", "Home");
        }

        // GET: Account/AccessDenied
        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }

        // GET: Account/Profile
        [Authorize]
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return RedirectToAction("Login");
            }

            var roles = await _userManager.GetRolesAsync(user);

            var model = new ProfileViewModel
            {
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email,
                UserName = user.UserName,
                Roles = roles.ToList(),
                PhoneNumber = user.PhoneNumber,
                CreatedAt = user.CreatedAt,
                EmailConfirmed = user.EmailConfirmed,
                LastLogin = user.LastLogin
            };

            return View(model);
        }

        // Helper method to send confirmation email
        private async Task SendConfirmationEmailAsync(ApplicationUser user, string confirmationLink)
        {
            var subject = "Confirm your email - Employee Management System";
            var message = EmailTemplates.GetConfirmationEmailTemplate(
                $"{user.FirstName} {user.LastName}",
                confirmationLink);

            await _emailSender.SendEmailAsync(user.Email, subject, message);

            _logger.LogInformation("Confirmation email sent to {Email}", user.Email);
        }

        // Helper method to add user to role (creates role if it doesn't exist)
        private async Task AddUserToRoleAsync(ApplicationUser user, string roleName)
        {
            // Check if role exists, create if not
            if (!await _roleManager.RoleExistsAsync(roleName))
            {
                await _roleManager.CreateAsync(new IdentityRole(roleName));
            }

            // Add user to role
            await _userManager.AddToRoleAsync(user, roleName);
        }
    }



  

  

   
}



