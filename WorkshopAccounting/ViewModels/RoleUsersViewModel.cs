using Microsoft.AspNetCore.Mvc.Rendering;

namespace WorkshopAccounting.ViewModels;

public class RoleUsersViewModel
{
    public string RoleId { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
    public List<UserViewModel> UsersInRole { get; set; } = new();
    public List<SelectListItem> AllUsers { get; set; } = new();
}

