using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using WorkshopAccounting.Models;

namespace WorkshopAccounting.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser, IdentityRole, string>(options)
{
    // Product models (generic - handles machines, spare parts, and any future product types)
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductCategory> ProductCategories => Set<ProductCategory>();
    public DbSet<ProductTransaction> ProductTransactions => Set<ProductTransaction>();
    public DbSet<Purchase> Purchases => Set<Purchase>(); // NEW: Purchase tracking
    
    // Expense models (for tracking expenses like salary, rent, transport, etc.)
    public DbSet<ExpenseCategory> ExpenseCategories => Set<ExpenseCategory>();
    public DbSet<Expense> Expenses => Set<Expense>();
    
    // Invoice and Bill models (Money In/Out tracking)
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceItem> InvoiceItems => Set<InvoiceItem>();
    public DbSet<Bill> Bills => Set<Bill>();
    public DbSet<BillItem> BillItems => Set<BillItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    
    // Challan models (Delivery documents)
    public DbSet<Challan> Challans => Set<Challan>();
    public DbSet<ChallanItem> ChallanItems => Set<ChallanItem>();
    
    // Journal models (Double-entry bookkeeping)
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();
    public DbSet<JournalEntryLine> JournalEntryLines => Set<JournalEntryLine>();
    
    // Inventory models (Stock tracking)
    public DbSet<InventoryTransaction> InventoryTransactions => Set<InventoryTransaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Convert all DateTime properties to UTC for PostgreSQL
        var dateTimeConverter = new ValueConverter<DateTime, DateTime>(
            v => v.Kind == DateTimeKind.Utc 
                ? v 
                : v.Kind == DateTimeKind.Local 
                    ? v.ToUniversalTime() 
                    : DateTime.SpecifyKind(v, DateTimeKind.Local).ToUniversalTime(),
            v => DateTime.SpecifyKind(v, DateTimeKind.Utc)
        );

        var nullableDateTimeConverter = new ValueConverter<DateTime?, DateTime?>(
            v => !v.HasValue 
                ? null 
                : v.Value.Kind == DateTimeKind.Utc 
                    ? v 
                    : v.Value.Kind == DateTimeKind.Local 
                        ? v.Value.ToUniversalTime() 
                        : DateTime.SpecifyKind(v.Value, DateTimeKind.Local).ToUniversalTime(),
            v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : null
        );

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                if (property.ClrType == typeof(DateTime))
                {
                    property.SetValueConverter(dateTimeConverter);
                }
                else if (property.ClrType == typeof(DateTime?))
                {
                    property.SetValueConverter(nullableDateTimeConverter);
                }
            }
        }

        base.OnModelCreating(modelBuilder);
        
        // Configure Identity table names (optional - keeps default names)
        // Identity tables will be created automatically

        // Product relationships
        modelBuilder.Entity<Product>()
            .HasMany(p => p.Transactions)
            .WithOne(t => t.Product!)
            .HasForeignKey(t => t.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ProductCategory>()
            .HasMany(c => c.Products)
            .WithOne(p => p.Category!)
            .HasForeignKey(p => p.ProductCategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        // Seed default product categories
        modelBuilder.Entity<ProductCategory>()
            .HasData(
                new ProductCategory { Id = 1, Name = "Machine", Description = "Machines and equipment" },
                new ProductCategory { Id = 2, Name = "Spare Parts", Description = "Spare parts and components" },
                new ProductCategory { Id = 3, Name = "Other", Description = "Other products" }
            );

        // Seed expense categories
        modelBuilder.Entity<ExpenseCategory>()
            .HasData(
                new ExpenseCategory { Id = 1, Name = "Godown Rent" },
                new ExpenseCategory { Id = 2, Name = "Staff Salary" },
                new ExpenseCategory { Id = 3, Name = "Transport" },
                new ExpenseCategory { Id = 4, Name = "Labour" },
                new ExpenseCategory { Id = 5, Name = "Food" },
                new ExpenseCategory { Id = 6, Name = "Miscellaneous" }
            );

        // Challan relationships (FIRST in workflow)
        modelBuilder.Entity<Challan>()
            .HasMany(c => c.Items)
            .WithOne(item => item.Challan!)
            .HasForeignKey(item => item.ChallanId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ChallanItem>()
            .HasOne(item => item.Product)
            .WithMany()
            .HasForeignKey(item => item.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        // Invoice relationships (SECOND in workflow - created FROM Challan, but Challan is optional)
        modelBuilder.Entity<Invoice>()
            .HasOne(i => i.Challan)
            .WithMany(c => c.Invoices)
            .HasForeignKey(i => i.ChallanId)
            .IsRequired(false) // Make ChallanId optional
            .OnDelete(DeleteBehavior.SetNull); // Set to null if challan is deleted

        modelBuilder.Entity<Invoice>()
            .HasMany(i => i.Items)
            .WithOne(item => item.Invoice!)
            .HasForeignKey(item => item.InvoiceId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Invoice>()
            .HasMany(i => i.Payments)
            .WithOne(p => p.Invoice!)
            .HasForeignKey(p => p.InvoiceId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<InvoiceItem>()
            .HasOne(item => item.Product)
            .WithMany()
            .HasForeignKey(item => item.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        // Bill relationships (THIRD in workflow - created FROM Invoice)
        modelBuilder.Entity<Bill>()
            .HasOne(b => b.Invoice)
            .WithMany(i => i.Bills)
            .HasForeignKey(b => b.InvoiceId)
            .OnDelete(DeleteBehavior.Restrict); // Cannot delete invoice if bill exists

        modelBuilder.Entity<Bill>()
            .HasMany(b => b.Items)
            .WithOne(item => item.Bill!)
            .HasForeignKey(item => item.BillId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Bill>()
            .HasMany(b => b.Payments)
            .WithOne(p => p.Bill!)
            .HasForeignKey(p => p.BillId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<BillItem>()
            .HasOne(item => item.Product)
            .WithMany()
            .HasForeignKey(item => item.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<BillItem>()
            .HasOne(item => item.Expense)
            .WithMany()
            .HasForeignKey(item => item.ExpenseId)
            .OnDelete(DeleteBehavior.Restrict);

        // Journal relationships
        modelBuilder.Entity<JournalEntry>()
            .HasMany(j => j.Lines)
            .WithOne(l => l.JournalEntry!)
            .HasForeignKey(l => l.JournalEntryId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<JournalEntryLine>()
            .HasOne(l => l.Account)
            .WithMany(a => a.JournalEntryLines)
            .HasForeignKey(l => l.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        // Seed default accounts (Chart of Accounts)
        modelBuilder.Entity<Account>()
            .HasData(
                // Assets
                new Account { Id = 1, Code = "1001", Name = "Cash", Type = AccountType.Cash, IsActive = true },
                new Account { Id = 2, Code = "1002", Name = "Bank", Type = AccountType.Bank, IsActive = true },
                new Account { Id = 3, Code = "1003", Name = "Accounts Receivable", Type = AccountType.AccountsReceivable, IsActive = true },
                new Account { Id = 4, Code = "1004", Name = "Inventory", Type = AccountType.Inventory, IsActive = true },
                
                // Liabilities
                new Account { Id = 5, Code = "2001", Name = "Accounts Payable", Type = AccountType.AccountsPayable, IsActive = true },
                
                // Equity
                new Account { Id = 6, Code = "3001", Name = "Capital", Type = AccountType.Capital, IsActive = true },
                new Account { Id = 7, Code = "3002", Name = "Retained Earnings", Type = AccountType.RetainedEarnings, IsActive = true },
                
                // Revenue
                new Account { Id = 8, Code = "4001", Name = "Sales Revenue Income", Type = AccountType.SalesRevenue, IsActive = true },
                new Account { Id = 9, Code = "4002", Name = "Other Income", Type = AccountType.OtherIncome, IsActive = true },
                
                // Expenses
                new Account { Id = 10, Code = "5001", Name = "Cost of Goods Sold Expense", Type = AccountType.CostOfGoodsSold, IsActive = true },
                new Account { Id = 11, Code = "5002", Name = "Operating Expense", Type = AccountType.OperatingExpense, IsActive = true },
                new Account { Id = 12, Code = "5003", Name = "Salary Expense", Type = AccountType.SalaryExpense, IsActive = true },
                new Account { Id = 13, Code = "5004", Name = "Rent Expense", Type = AccountType.RentExpense, IsActive = true },
                new Account { Id = 14, Code = "5005", Name = "Transport Expense", Type = AccountType.TransportExpense, IsActive = true },
                new Account { Id = 15, Code = "5006", Name = "Other Expense", Type = AccountType.OtherExpense, IsActive = true }
            );
    }

    public override int SaveChanges()
    {
        return base.SaveChanges();
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await base.SaveChangesAsync(cancellationToken);
    }
  
}
