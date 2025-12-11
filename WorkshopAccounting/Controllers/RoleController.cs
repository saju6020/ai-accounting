using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using WorkshopAccounting.ViewModels;

namespace WorkshopAccounting.Controllers;

[Authorize(Roles = "Admin")]
public class RoleController : Controller
{
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly UserManager<WorkshopAccounting.Models.ApplicationUser> _userManager;
    private readonly ILogger<RoleController> _logger;

    public RoleController(
        RoleManager<IdentityRole> roleManager,
        UserManager<WorkshopAccounting.Models.ApplicationUser> userManager,
        ILogger<RoleController> logger)
    {
        _roleManager = roleManager;
        _userManager = userManager;
        _logger = logger;
    }

    public IActionResult Index()
    {
        var roles = _roleManager.Roles.ToList();
        var roleViewModels = roles.Select(r => new RoleViewModel
        {
            Id = r.Id,
            Name = r.Name ?? string.Empty,
            UserCount = _userManager.GetUsersInRoleAsync(r.Name ?? string.Empty).Result.Count
        }).ToList();

        return View(roleViewModels);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RoleViewModel model)
    {
        if (ModelState.IsValid)
        {
            var roleExists = await _roleManager.RoleExistsAsync(model.Name);
            if (roleExists)
            {
                ModelState.AddModelError("Name", "Role already exists.");
                return View(model);
            }

            var role = new IdentityRole(model.Name);
            var result = await _roleManager.CreateAsync(role);

            if (result.Succeeded)
            {
                _logger.LogInformation("Role {RoleName} created by {User}.", model.Name, User.Identity?.Name);
                TempData["SuccessMessage"] = $"Role '{model.Name}' created successfully.";
                return RedirectToAction(nameof(Index));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
        }

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        var role = await _roleManager.FindByIdAsync(id);
        if (role == null)
        {
            return NotFound();
        }

        var model = new RoleViewModel
        {
            Id = role.Id,
            Name = role.Name ?? string.Empty
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(RoleViewModel model)
    {
        if (ModelState.IsValid)
        {
            var role = await _roleManager.FindByIdAsync(model.Id);
            if (role == null)
            {
                return NotFound();
            }

            // Check if new name already exists
            var roleWithSameName = await _roleManager.FindByNameAsync(model.Name);
            if (roleWithSameName != null && roleWithSameName.Id != role.Id)
            {
                ModelState.AddModelError("Name", "A role with this name already exists.");
                return View(model);
            }

            role.Name = model.Name;
            var result = await _roleManager.UpdateAsync(role);

            if (result.Succeeded)
            {
                _logger.LogInformation("Role {RoleId} updated by {User}.", model.Id, User.Identity?.Name);
                TempData["SuccessMessage"] = "Role updated successfully.";
                return RedirectToAction(nameof(Index));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id)
    {
        var role = await _roleManager.FindByIdAsync(id);
        if (role == null)
        {
            return NotFound();
        }

        // Check if role has users
        var usersInRole = await _userManager.GetUsersInRoleAsync(role.Name ?? string.Empty);
        if (usersInRole.Any())
        {
            TempData["ErrorMessage"] = $"Cannot delete role '{role.Name}' because it has {usersInRole.Count} user(s) assigned.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _roleManager.DeleteAsync(role);
        if (result.Succeeded)
        {
            _logger.LogInformation("Role {RoleName} deleted by {User}.", role.Name, User.Identity?.Name);
            TempData["SuccessMessage"] = $"Role '{role.Name}' deleted successfully.";
        }
        else
        {
            TempData["ErrorMessage"] = "An error occurred while deleting the role.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> ManageUsers(string id)
    {
        var role = await _roleManager.FindByIdAsync(id);
        if (role == null)
        {
            return NotFound();
        }

        var usersInRole = await _userManager.GetUsersInRoleAsync(role.Name ?? string.Empty);
        var allUsers = _userManager.Users.ToList();

        var model = new RoleUsersViewModel
        {
            RoleId = role.Id,
            RoleName = role.Name ?? string.Empty,
            UsersInRole = usersInRole.Select(u => new UserViewModel
            {
                Id = u.Id,
                Email = u.Email ?? string.Empty,
                FirstName = u.FirstName,
                LastName = u.LastName,
                IsActive = u.IsActive
            }).ToList(),
            AllUsers = allUsers.Select(u => new SelectListItem
            {
                Value = u.Id,
                Text = $"{u.FirstName} {u.LastName} ({u.Email})"
            }).ToList()
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddUserToRole(string roleId, string userId)
    {
        var role = await _roleManager.FindByIdAsync(roleId);
        var user = await _userManager.FindByIdAsync(userId);

        if (role == null || user == null)
        {
            return NotFound();
        }

        var result = await _userManager.AddToRoleAsync(user, role.Name ?? string.Empty);
        if (result.Succeeded)
        {
            TempData["SuccessMessage"] = $"User added to role '{role.Name}' successfully.";
        }
        else
        {
            TempData["ErrorMessage"] = "An error occurred while adding user to role.";
        }

        return RedirectToAction(nameof(ManageUsers), new { id = roleId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveUserFromRole(string roleId, string userId)
    {
        var role = await _roleManager.FindByIdAsync(roleId);
        var user = await _userManager.FindByIdAsync(userId);

        if (role == null || user == null)
        {
            return NotFound();
        }

        var result = await _userManager.RemoveFromRoleAsync(user, role.Name ?? string.Empty);
        if (result.Succeeded)
        {
            TempData["SuccessMessage"] = $"User removed from role '{role.Name}' successfully.";
        }
        else
        {
            TempData["ErrorMessage"] = "An error occurred while removing user from role.";
        }

        return RedirectToAction(nameof(ManageUsers), new { id = roleId });
    }
}

