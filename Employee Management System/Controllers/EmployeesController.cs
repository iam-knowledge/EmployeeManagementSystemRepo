// Controllers/EmployeeController.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Employee_Management_System.Models;
using Employee_Management_System.Data;
using System.Linq;
using System.Threading.Tasks;

namespace Employee_Management_System.Controllers
{
   // [Authorize(Roles = "Admin,Manager")]
    public class EmployeeController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly AppDbContext _context;

        public EmployeeController(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            AppDbContext context)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
        }

        // GET: Employee/Dashboard
        public async Task<IActionResult> Dashboard(string searchString, string sortOrder, string currentFilter, int? pageNumber)
        {
            ViewData["CurrentSort"] = sortOrder;
            ViewData["NameSortParm"] = string.IsNullOrEmpty(sortOrder) ? "name_desc" : "";
            ViewData["DateSortParm"] = sortOrder == "Date" ? "date_desc" : "Date";
            ViewData["CurrentFilter"] = searchString;

            // Query users from database using both UserManager and direct DbContext
            var users = _userManager.Users.AsQueryable();

            // Apply search filter
            if (!string.IsNullOrEmpty(searchString))
            {
                users = users.Where(u =>
                    u.FirstName.Contains(searchString) ||
                    u.LastName.Contains(searchString) ||
                    u.Email.Contains(searchString) ||
                    (u.FirstName + " " + u.LastName).Contains(searchString));
            }

            // Apply sorting
            switch (sortOrder)
            {
                case "name_desc":
                    users = users.OrderByDescending(u => u.LastName);
                    break;
                case "Date":
                    users = users.OrderBy(u => u.CreatedAt);
                    break;
                case "date_desc":
                    users = users.OrderByDescending(u => u.CreatedAt);
                    break;
                default:
                    users = users.OrderBy(u => u.LastName).ThenBy(u => u.FirstName);
                    break;
            }

            // Get roles for all users efficiently using a dictionary
            var usersList = await users.ToListAsync();
            var userRoles = new Dictionary<string, List<string>>();

            foreach (var user in usersList)
            {
                var roles = await _userManager.GetRolesAsync(user);
                userRoles[user.Id] = roles.ToList();
            }

            var employeeViewModels = usersList.Select(employee => new EmployeeDashboardViewModel
            {
                Id = employee.Id,
                FirstName = employee.FirstName,
                LastName = employee.LastName,
                Email = employee.Email,
                PhoneNumber = employee.PhoneNumber,
                UserName = employee.UserName,
                CreatedAt = employee.CreatedAt,
                IsActive = employee.IsActive,
                LastLogin = employee.LastLogin,
                ProfileImagePath = employee.ProfileImagePath,
                Roles = userRoles.ContainsKey(employee.Id) ? userRoles[employee.Id] : new List<string>(),
                UseCustomImage = employee.UseCustomImage
            }).ToList();

            // Add statistics to ViewBag for dashboard summary
            ViewBag.TotalEmployees = employeeViewModels.Count;
            ViewBag.ActiveEmployees = employeeViewModels.Count(e => e.IsActive);
            ViewBag.InactiveEmployees = employeeViewModels.Count(e => !e.IsActive);
            ViewBag.RecentEmployees = employeeViewModels.Count(e => e.CreatedAt >= DateTime.UtcNow.AddDays(-30));

            // Get department distribution (if you have departments in your employee data)
            // This is just an example - you might need to adjust based on your actual schema
            //var departmentCounts = await _context.Database.SqlQuery<string>($@"
            //    SELECT Department, COUNT(*) as Count 
            //    FROM AspNetUsers 
            //    GROUP BY Department
            //").ToListAsync();

            return View(employeeViewModels);
        }

        // GET: Employee/Details/5
        public async Task<IActionResult> Details(string id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var employee = await _userManager.Users
                .FirstOrDefaultAsync(u => u.Id == id);

            if (employee == null)
            {
                return NotFound();
            }

            var roles = await _userManager.GetRolesAsync(employee);

            // Get additional employee-related data from other tables if needed
            // For example, if you have EmployeeDetails table
            // var employeeDetails = await _context.EmployeeDetails
            //     .FirstOrDefaultAsync(ed => ed.UserId == id);

            var viewModel = new EmployeeDetailsViewModel
            {
                Id = employee.Id,
                FirstName = employee.FirstName,
                LastName = employee.LastName,
                Email = employee.Email,
                PhoneNumber = employee.PhoneNumber,
                UserName = employee.UserName,
                CreatedAt = employee.CreatedAt,
                IsActive = employee.IsActive,
                LastLogin = employee.LastLogin,
                ProfileImagePath = employee.ProfileImagePath,
                Roles = roles.ToList(),
                EmailConfirmed = employee.EmailConfirmed,
                PhoneNumberConfirmed = employee.PhoneNumberConfirmed,
                TwoFactorEnabled = employee.TwoFactorEnabled,
                UseCustomImage = employee.UseCustomImage
            };

            return View(viewModel);
        }

        // POST: Employee/ToggleStatus/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(string id)
        {
            var employee = await _userManager.FindByIdAsync(id);
            if (employee == null)
            {
                return NotFound();
            }

            employee.IsActive = !employee.IsActive;
            var result = await _userManager.UpdateAsync(employee);

            if (result.Succeeded)
            {
                // Log the action in audit log if you have one
                // await _context.AuditLogs.AddAsync(new AuditLog { ... });
                // await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Employee status updated successfully.";
            }
            else
            {
                TempData["ErrorMessage"] = "Error updating employee status.";
            }

            return RedirectToAction(nameof(Dashboard));
        }

        // GET: Employee/Edit/5
        public async Task<IActionResult> Edit(string id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var employee = await _userManager.FindByIdAsync(id);
            if (employee == null)
            {
                return NotFound();
            }

            var roles = await _userManager.GetRolesAsync(employee);
            var allRoles = await _roleManager.Roles.Select(r => r.Name).ToListAsync();

            var viewModel = new EditEmployeeViewModel
            {
                Id = employee.Id,
                FirstName = employee.FirstName,
                LastName = employee.LastName,
                Email = employee.Email,
                PhoneNumber = employee.PhoneNumber,
                UserName = employee.UserName,
                IsActive = employee.IsActive,
                SelectedRoles = roles.ToList(),
                AvailableRoles = allRoles,
                UseCustomImage = employee.UseCustomImage
            };

            return View(viewModel);
        }

        // POST: Employee/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, EditEmployeeViewModel model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                var employee = await _userManager.FindByIdAsync(id);
                if (employee == null)
                {
                    return NotFound();
                }

                // Update basic info
                employee.FirstName = model.FirstName;
                employee.LastName = model.LastName;
                employee.Email = model.Email;
                employee.UserName = model.UserName;
                employee.PhoneNumber = model.PhoneNumber;
                employee.IsActive = model.IsActive;
                employee.UseCustomImage = model.UseCustomImage;

                var updateResult = await _userManager.UpdateAsync(employee);

                if (updateResult.Succeeded)
                {
                    // Update roles
                    var currentRoles = await _userManager.GetRolesAsync(employee);
                    await _userManager.RemoveFromRolesAsync(employee, currentRoles);

                    if (model.SelectedRoles != null && model.SelectedRoles.Any())
                    {
                        await _userManager.AddToRolesAsync(employee, model.SelectedRoles);
                    }

                    TempData["SuccessMessage"] = "Employee updated successfully.";
                    return RedirectToAction(nameof(Dashboard));
                }

                foreach (var error in updateResult.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }
            }

            // Reload available roles if validation fails
            model.AvailableRoles = await _roleManager.Roles.Select(r => r.Name).ToListAsync();
            return View(model);
        }

        // GET: Employee/Create
        public async Task<IActionResult> Create()
        {
            var model = new CreateEmployeeViewModel
            {
                AvailableRoles = await _roleManager.Roles.Select(r => r.Name).ToListAsync()
            };
            return View(model);
        }

        // POST: Employee/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateEmployeeViewModel model)
        {
            if (ModelState.IsValid)
            {
                var employee = new ApplicationUser
                {
                    FirstName = model.FirstName,
                    LastName = model.LastName,
                    Email = model.Email,
                    UserName = model.Email, // Use email as username by default
                    PhoneNumber = model.PhoneNumber,
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true,
                    UseCustomImage = false,
                    EmailConfirmed = true // Auto-confirm email for admin-created users
                };

                // Create user with password
                var result = await _userManager.CreateAsync(employee, model.Password);

                if (result.Succeeded)
                {
                    // Assign roles if selected
                    if (model.SelectedRoles != null && model.SelectedRoles.Any())
                    {
                        await _userManager.AddToRolesAsync(employee, model.SelectedRoles);
                    }

                    // Optionally add to EmployeeDetails table if you have one
                    // var employeeDetails = new EmployeeDetails
                    // {
                    //     UserId = employee.Id,
                    //     HireDate = DateTime.UtcNow,
                    //     // Other properties
                    // };
                    // _context.EmployeeDetails.Add(employeeDetails);
                    // await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Employee created successfully.";
                    return RedirectToAction(nameof(Dashboard));
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }
            }

            model.AvailableRoles = await _roleManager.Roles.Select(r => r.Name).ToListAsync();
            return View(model);
        }

        [Authorize(Roles = "Admin,Manager")]
        // POST: Employee/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            var employee = await _userManager.FindByIdAsync(id);
            if (employee == null)
            {
                return NotFound();
            }

            // Check if employee has related records before deleting
            // var hasRelatedRecords = await _context.EmployeeDetails.AnyAsync(ed => ed.UserId == id);
            // if (hasRelatedRecords)
            // {
            //     TempData["ErrorMessage"] = "Cannot delete employee with related records.";
            //     return RedirectToAction(nameof(Dashboard));
            // }

            var result = await _userManager.DeleteAsync(employee);

            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Employee deleted successfully.";
            }
            else
            {
                TempData["ErrorMessage"] = "Error deleting employee.";
            }

            return RedirectToAction(nameof(Dashboard));
        }

        // GET: Employee/Export
        public async Task<IActionResult> Export()
        {
            var employees = await _userManager.Users
                .OrderBy(u => u.LastName)
                .ThenBy(u => u.FirstName)
                .ToListAsync();

            // Build CSV content
            var csv = "FirstName,LastName,Email,PhoneNumber,UserName,CreatedAt,IsActive\n";
            foreach (var emp in employees)
            {
                csv += $"{emp.FirstName},{emp.LastName},{emp.Email},{emp.PhoneNumber},{emp.UserName},{emp.CreatedAt:yyyy-MM-dd},{emp.IsActive}\n";
            }

            var bytes = System.Text.Encoding.UTF8.GetBytes(csv);
            return File(bytes, "text/csv", $"Employees_{DateTime.Now:yyyyMMdd}.csv");
        }

        // API endpoint for AJAX requests
        [HttpGet]
        public async Task<IActionResult> GetEmployeeStats()
        {
            var employees = await _userManager.Users.ToListAsync();

            var stats = new
            {
                Total = employees.Count,
                Active = employees.Count(e => e.IsActive),
                Inactive = employees.Count(e => !e.IsActive),
                NewThisMonth = employees.Count(e => e.CreatedAt >= DateTime.UtcNow.AddDays(-30))
            };

            return Json(stats);
        }
    }
}