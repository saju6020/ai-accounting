using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WorkshopAccounting.Models;

namespace WorkshopAccounting.Data;

/// <summary>
/// Database initializer to seed roles and sample users
/// </summary>
public static class DbInitializer
{
    public static async Task InitializeAsync(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager)
    {
        // Ensure database is created
        await context.Database.MigrateAsync();

        // Seed roles
        await SeedRolesAsync(roleManager);

        // Seed users
        await SeedUsersAsync(userManager, roleManager);

        // Seed accounts (Chart of Accounts)
        await SeedAccountsAsync(context);
    }

    private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        var roles = Constants.Roles.All;

        foreach (var roleName in roles)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }
    }

    private static async Task SeedUsersAsync(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager)
    {
        // Admin User
        var adminEmail = "admin@workshop.com";
        if (await userManager.FindByEmailAsync(adminEmail) == null)
        {
            var admin = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                FirstName = "System",
                LastName = "Administrator",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var result = await userManager.CreateAsync(admin, "Admin@123");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(admin, Constants.Roles.Admin);
            }
        }

        // Company Manager User
        var managerEmail = "manager@workshop.com";
        if (await userManager.FindByEmailAsync(managerEmail) == null)
        {
            var manager = new ApplicationUser
            {
                UserName = managerEmail,
                Email = managerEmail,
                EmailConfirmed = true,
                FirstName = "John",
                LastName = "Manager",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var result = await userManager.CreateAsync(manager, "Manager@123");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(manager, Constants.Roles.CompanyManager);
            }
        }

        // Accountant User
        var accountantEmail = "accountant@workshop.com";
        if (await userManager.FindByEmailAsync(accountantEmail) == null)
        {
            var accountant = new ApplicationUser
            {
                UserName = accountantEmail,
                Email = accountantEmail,
                EmailConfirmed = true,
                FirstName = "Sarah",
                LastName = "Accountant",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var result = await userManager.CreateAsync(accountant, "Accountant@123");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(accountant, Constants.Roles.Accountant);
            }
        }
    }

    private static async Task SeedAccountsAsync(ApplicationDbContext context)
    {
        // Check if accounts already exist
        if (await context.Accounts.AnyAsync())
        {
            return; // Accounts already seeded
        }

        var accounts = new List<Account>
        {
            // Assets (1000-1999)
            new Account { Code = Constants.AccountCodes.Cash, Name = "Cash", Type = AccountType.Cash, Description = "Cash on hand", IsActive = true },
            new Account { Code = Constants.AccountCodes.Bank, Name = "Bank Account", Type = AccountType.Bank, Description = "Bank account", IsActive = true },
            new Account { Code = Constants.AccountCodes.AccountsReceivable, Name = "Accounts Receivable", Type = AccountType.AccountsReceivable, Description = "Money owed by customers", IsActive = true },
            new Account { Code = Constants.AccountCodes.Inventory, Name = "Inventory", Type = AccountType.Inventory, Description = "Product inventory", IsActive = true },
            
            // Liabilities (2000-2999)
            new Account { Code = Constants.AccountCodes.AccountsPayable, Name = "Accounts Payable", Type = AccountType.AccountsPayable, Description = "Money owed to suppliers", IsActive = true },
            
            // Equity (3000-3999)
            new Account { Code = Constants.AccountCodes.Capital, Name = "Capital", Type = AccountType.Capital, Description = "Owner's capital", IsActive = true },
            new Account { Code = Constants.AccountCodes.RetainedEarnings, Name = "Retained Earnings", Type = AccountType.RetainedEarnings, Description = "Retained earnings", IsActive = true },
            
            // Revenue (4000-4999)
            new Account { Code = Constants.AccountCodes.SalesRevenue, Name = "Sales Revenue", Type = AccountType.SalesRevenue, Description = "Revenue from sales", IsActive = true },
            new Account { Code = Constants.AccountCodes.OtherIncome, Name = "Other Income", Type = AccountType.OtherIncome, Description = "Other income sources", IsActive = true },
            
            // Expenses (5000-5999)
            new Account { Code = Constants.AccountCodes.CostOfGoodsSold, Name = "Cost of Goods Sold", Type = AccountType.CostOfGoodsSold, Description = "Cost of products sold", IsActive = true },
            new Account { Code = Constants.AccountCodes.OperatingExpense, Name = "Operating Expense", Type = AccountType.OperatingExpense, Description = "General operating expenses", IsActive = true },
            new Account { Code = Constants.AccountCodes.SalaryExpense, Name = "Salary Expense", Type = AccountType.SalaryExpense, Description = "Employee salaries", IsActive = true },
            new Account { Code = Constants.AccountCodes.RentExpense, Name = "Rent Expense", Type = AccountType.RentExpense, Description = "Rent payments", IsActive = true },
            new Account { Code = Constants.AccountCodes.TransportExpense, Name = "Transport Expense", Type = AccountType.TransportExpense, Description = "Transportation costs", IsActive = true },
            new Account { Code = Constants.AccountCodes.OtherExpense, Name = "Other Expense", Type = AccountType.OtherExpense, Description = "Other miscellaneous expenses", IsActive = true }
        };

        await context.Accounts.AddRangeAsync(accounts);
        await context.SaveChangesAsync();
    }
}

