using System.ComponentModel.DataAnnotations;
using ExpenseTracker.Models;

namespace ExpenseTracker.Dtos;

public record TransactionDto(
    int Id, decimal Amount, DateOnly Date, TransactionType Type, string? Description);

public record CreateTransactionDto(
    [Range(typeof(decimal), "0.01", "1000000000", ParseLimitsInInvariantCulture = true)] decimal Amount,
    [Required] DateOnly? Date,
    [EnumDataType(typeof(TransactionType))] TransactionType Type,
    [StringLength(200)] string? Description);

public record UpdateTransactionDto(
    [Range(typeof(decimal), "0.01", "1000000000", ParseLimitsInInvariantCulture = true)] decimal Amount,
    [Required] DateOnly? Date,
    [EnumDataType(typeof(TransactionType))] TransactionType Type,
    [StringLength(200)] string? Description);

public record MonthSummaryDto(
    decimal Income, decimal Expenses, decimal Balance, List<TransactionDto> Items);
