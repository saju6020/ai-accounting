namespace WorkshopAccounting.ViewModels;

public class DashboardViewModel
{
    public decimal TotalPurchase { get; set; }
    public decimal TotalRepairCost { get; set; }
    public decimal TotalSale { get; set; }
    public decimal TotalExpense { get; set; }

    // Invoice and Bill summaries (Money In/Out)
    public decimal TotalInvoices { get; set; }
    public decimal TotalInvoicePayments { get; set; }
    public decimal PendingInvoiceAmount { get; set; }
    public decimal TotalBills { get; set; }
    public decimal TotalBillPayments { get; set; }
    public decimal PendingBillAmount { get; set; }

    public decimal GrossProfit => TotalSale - (TotalPurchase + TotalRepairCost);
    public decimal NetProfit => GrossProfit - TotalExpense;
    public decimal NetCashFlow => TotalInvoicePayments - TotalBillPayments;
}

