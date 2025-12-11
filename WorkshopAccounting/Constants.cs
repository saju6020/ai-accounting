namespace WorkshopAccounting;

/// <summary>
/// Application-wide constants to eliminate magic strings
/// </summary>
public static class Constants
{
    /// <summary>
    /// Document number prefixes
    /// </summary>
    public static class DocumentPrefixes
    {
        public const string Invoice = "INV";
        public const string Bill = "BILL";
        public const string Challan = "CH";
        public const string Journal = "JE";
        public const string Purchase = "PUR-";
    }

    /// <summary>
    /// User role names
    /// </summary>
    public static class Roles
    {
        public const string Admin = "Admin";
        public const string CompanyManager = "CompanyManager";
        public const string Accountant = "Accountant";
        
        public static readonly string[] All = { Admin, CompanyManager, Accountant };
    }

    /// <summary>
    /// Account codes for chart of accounts
    /// </summary>
    public static class AccountCodes
    {
        // Assets (1000-1999)
        public const string Cash = "1001";
        public const string Bank = "1002";
        public const string AccountsReceivable = "1003";
        public const string Inventory = "1004";
        
        // Liabilities (2000-2999)
        public const string AccountsPayable = "2001";
        
        // Equity (3000-3999)
        public const string Capital = "3001";
        public const string RetainedEarnings = "3002";
        
        // Revenue (4000-4999)
        public const string SalesRevenue = "4001";
        public const string OtherIncome = "4002";
        
        // Expenses (5000-5999)
        public const string CostOfGoodsSold = "5001";
        public const string OperatingExpense = "5002";
        public const string SalaryExpense = "5003";
        public const string RentExpense = "5004";
        public const string TransportExpense = "5005";
        public const string OtherExpense = "5006";
    }
}
