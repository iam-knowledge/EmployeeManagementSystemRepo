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
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly IAvatarService _avatarService;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ILogger<AccountController> logger,
            RoleManager<IdentityRole> roleManager,
            IEmailSender emailSender,
            IWebHostEnvironment webHostEnvironment,
            IAvatarService avatarService)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _logger = logger;
            _roleManager = roleManager;
            _emailSender = emailSender;
            _webHostEnvironment = webHostEnvironment;
            _avatarService = avatarService;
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
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return NotFound($"Unable to load user with ID '{_userManager.GetUserId(User)}'.");
            }

            var roles = await _userManager.GetRolesAsync(user);

            var model = new ProfileViewModel
            {
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email ?? string.Empty,
                UserName = user.UserName ?? string.Empty,
                PhoneNumber = user.PhoneNumber,
                CreatedAt = user.CreatedAt,
                EmailConfirmed = user.EmailConfirmed,
                LastLogin = user.LastLogin,
                Roles = roles.ToList(),
                ProfileImagePath = user.ProfileImagePath,
                UseCustomImage = user.UseCustomImage,
                AvatarUrl = _avatarService.GenerateAvatarUrl(user.FirstName, user.LastName, user.Email)
            };

            return View(model);
        }

    

        [HttpGet]
        public async Task<IActionResult> EditProfile()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return NotFound($"Unable to load user with ID '{_userManager.GetUserId(User)}'.");
            }

            var model = new EditProfileViewModel
            {
                FirstName = user.FirstName,
                LastName = user.LastName,
                PhoneNumber = user.PhoneNumber,
                CurrentProfileImagePath = user.ProfileImagePath,
                UseCustomImage = user.UseCustomImage,
                AvatarUrl = _avatarService.GenerateAvatarUrl(user.FirstName, user.LastName, user.Email)
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProfile(EditProfileViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.AvatarUrl = _avatarService.GenerateAvatarUrl(model.FirstName, model.LastName);
                return View(model);
            }

            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return NotFound($"Unable to load user with ID '{_userManager.GetUserId(User)}'.");
            }

            // Update basic info
            user.FirstName = model.FirstName;
            user.LastName = model.LastName;
            user.PhoneNumber = model.PhoneNumber;

            // Handle image removal
            if (model.RemoveImage)
            {
                // Delete custom image if exists
                if (!string.IsNullOrEmpty(user.ProfileImagePath))
                {
                    var oldFilePath = Path.Combine(_webHostEnvironment.WebRootPath,
                        user.ProfileImagePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

                    if (System.IO.File.Exists(oldFilePath))
                    {
                        System.IO.File.Delete(oldFilePath);
                    }

                    user.ProfileImagePath = null;
                    user.UseCustomImage = false;
                }
            }
            // Handle new image upload
            else if (model.ProfileImage != null && model.ProfileImage.Length > 0)
            {
                // Validate file
                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
                var fileExtension = Path.GetExtension(model.ProfileImage.FileName).ToLowerInvariant();

                if (!allowedExtensions.Contains(fileExtension))
                {
                    ModelState.AddModelError("ProfileImage", "Please upload a valid image file (jpg, jpeg, png, or gif)");
                    model.AvatarUrl = _avatarService.GenerateAvatarUrl(model.FirstName, model.LastName);
                    return View(model);
                }

                if (model.ProfileImage.Length > 5 * 1024 * 1024)
                {
                    ModelState.AddModelError("ProfileImage", "File size cannot exceed 5MB");
                    model.AvatarUrl = _avatarService.GenerateAvatarUrl(model.FirstName, model.LastName);
                    return View(model);
                }

                // Create uploads directory
                var uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "profiles");
                Directory.CreateDirectory(uploadsFolder);

                // Generate unique filename with user ID for easier management
                var userId = await _userManager.GetUserIdAsync(user);
                var uniqueFileName = $"{userId}_{DateTime.Now:yyyyMMddHHmmss}{fileExtension}";
                var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                // Delete old custom image if exists
                if (!string.IsNullOrEmpty(user.ProfileImagePath))
                {
                    var oldFilePath = Path.Combine(_webHostEnvironment.WebRootPath,
                        user.ProfileImagePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

                    if (System.IO.File.Exists(oldFilePath))
                    {
                        System.IO.File.Delete(oldFilePath);
                    }
                }

                // Save new image
                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await model.ProfileImage.CopyToAsync(fileStream);
                }

                // Update user
                user.ProfileImagePath = $"/uploads/profiles/{uniqueFileName}";
                user.UseCustomImage = true;
            }
            // Handle avatar selection
            else if (model.UseCustomImage == false)
            {
                // User wants to use avatar instead of custom image
                if (!string.IsNullOrEmpty(user.ProfileImagePath))
                {
                    // Delete custom image
                    var oldFilePath = Path.Combine(_webHostEnvironment.WebRootPath,
                        user.ProfileImagePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

                    if (System.IO.File.Exists(oldFilePath))
                    {
                        System.IO.File.Delete(oldFilePath);
                    }

                    user.ProfileImagePath = null;
                }

                user.UseCustomImage = false;
            }

            var result = await _userManager.UpdateAsync(user);

            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Your profile has been updated successfully.";
                return RedirectToAction(nameof(Profile));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            model.AvatarUrl = _avatarService.GenerateAvatarUrl(model.FirstName, model.LastName);
            return View(model);
        }
        

        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Get the current user
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return NotFound($"Unable to load user with ID '{_userManager.GetUserId(User)}'.");
            }

            // Change the password
            var changePasswordResult = await _userManager.ChangePasswordAsync(user,
                model.CurrentPassword, model.NewPassword);

            if (changePasswordResult.Succeeded)
            {
                // Update security stamp to invalidate existing cookies
                await _userManager.UpdateSecurityStampAsync(user);

                // Sign in the user with the new password
                await _signInManager.RefreshSignInAsync(user);

                TempData["SuccessMessage"] = "Your password has been changed successfully.";
                return RedirectToAction(nameof(Profile));
            }

            // If change failed, add errors to ModelState
            foreach (var error in changePasswordResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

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



