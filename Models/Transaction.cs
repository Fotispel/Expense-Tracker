namespace ExpenseTracker.Models;

public enum TransactionType { Income, Expense }

public class Transaction
{
    public int Id { get; set; }
    public decimal Amount { get; set; }
    public DateOnly Date { get; set; }
    public TransactionType Type { get; set; }
    public string? Description { get; set; }
}
