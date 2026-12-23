using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using ExpenseTracker.Data;
using ExpenseTracker.Dtos;
using ExpenseTracker.Models;
using Microsoft.EntityFrameworkCore;

const string GetTransactionEndpointName = "GetTransaction";

var builder = WebApplication.CreateBuilder(args);

var dbFolder = Path.Combine(builder.Environment.ContentRootPath, "Database");
Directory.CreateDirectory(dbFolder);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite($"Data Source={Path.Combine(dbFolder, "tracker.db")}"));
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddValidation();   // ελέγχει τα [Range], [Required] κ.λπ.

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();
}

app.UseDefaultFiles();
app.UseStaticFiles();

// Get transactions for a month
app.MapGet("/api/transactions", async (
    [Range(2000, 2100)] int year, [Range(1, 12)] int month, AppDbContext db) =>
{
    var items = await InMonth(db, year, month)
        .OrderByDescending(t => t.Date)
        .ToListAsync();

    var income = items.Where(t => t.Type == TransactionType.Income).Sum(t => t.Amount);
    var expenses = items.Where(t => t.Type == TransactionType.Expense).Sum(t => t.Amount);

    return new MonthSummaryDto(income, expenses, income - expenses, items.Select(ToDto).ToList());
});

// Get transaction by id
app.MapGet("/api/transactions/{id:int}", async (int id, AppDbContext db) =>
{
    var transaction = await db.Transactions.FindAsync(id);

    return transaction is null ? Results.NotFound() : Results.Ok(ToDto(transaction));
})
.WithName(GetTransactionEndpointName);

// Add a new transaction
app.MapPost("/api/transactions", async (CreateTransactionDto newTransaction, AppDbContext db) =>
{
    var transaction = new Transaction
    {
        Amount = newTransaction.Amount,
        Date = newTransaction.Date!.Value,
        Type = newTransaction.Type,
        Description = newTransaction.Description
    };

    db.Transactions.Add(transaction);
    await db.SaveChangesAsync();

    return Results.CreatedAtRoute(
        GetTransactionEndpointName, new { id = transaction.Id }, ToDto(transaction));
});

// Edit an existing transaction
app.MapPut("/api/transactions/{id:int}", async (
    int id, UpdateTransactionDto updated, AppDbContext db) =>
{
    var transaction = await db.Transactions.FindAsync(id);

    if (transaction is null)
    {
        return Results.NotFound();
    }

    transaction.Amount = updated.Amount;
    transaction.Date = updated.Date!.Value;
    transaction.Type = updated.Type;
    transaction.Description = updated.Description;
    await db.SaveChangesAsync();

    return Results.NoContent();
});

// Delete a transaction by id
app.MapDelete("/api/transactions/{id:int}", async (int id, AppDbContext db) =>
{
    await db.Transactions.Where(t => t.Id == id).ExecuteDeleteAsync();

    return Results.NoContent();
});

// Delete all transactions for a month
app.MapDelete("/api/transactions/month", async (
    [Range(2000, 2100)] int year, [Range(1, 12)] int month, AppDbContext db) =>
{
    await InMonth(db, year, month).ExecuteDeleteAsync();

    return Results.NoContent();
});

app.Run();

static IQueryable<Transaction> InMonth(AppDbContext db, int year, int month)
{
    var start = new DateOnly(year, month, 1);
    var end = start.AddMonths(1);
    return db.Transactions.Where(t => t.Date >= start && t.Date < end);
}

static TransactionDto ToDto(Transaction t) =>
    new(t.Id, t.Amount, t.Date, t.Type, t.Description);
