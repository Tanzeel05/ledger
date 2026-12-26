using System.Security.Claims;
using Ledger.Api.Auth;
using Ledger.Api.Data;
using Ledger.Domain;
using Ledger.Shared;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Api.Endpoints;

public static class ReportEndpoints
{
    public static void MapReportEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/reports").WithTags("reports").RequireAuthorization();

        group.MapGet("/trial-balance", async (ClaimsPrincipal user, LedgerDbContext db) =>
        {
            var (accounts, entries) = await LoadAsync(db, user.RequireUserId());
            return Results.Ok(Reports.TrialBalance(accounts, entries).ToDto());
        });

        group.MapGet("/income-statement", async (ClaimsPrincipal user, LedgerDbContext db, DateOnly? from, DateOnly? to) =>
        {
            var (accounts, entries) = await LoadAsync(db, user.RequireUserId());
            var f = from ?? new DateOnly(DateTime.UtcNow.Year, 1, 1);
            var t = to ?? DateOnly.FromDateTime(DateTime.UtcNow);
            return Results.Ok(Reports.IncomeStatement(accounts, entries, f, t).ToDto());
        });

        group.MapGet("/balance-sheet", async (ClaimsPrincipal user, LedgerDbContext db, DateOnly? asOf) =>
        {
            var (accounts, entries) = await LoadAsync(db, user.RequireUserId());
            var date = asOf ?? DateOnly.FromDateTime(DateTime.UtcNow);
            return Results.Ok(Reports.BalanceSheet(accounts, entries, date).ToDto());
        });

        group.MapGet("/dashboard", async (ClaimsPrincipal user, LedgerDbContext db) =>
        {
            var (accounts, entries) = await LoadAsync(db, user.RequireUserId());
            var now = DateTime.UtcNow;
            var monthStart = new DateOnly(now.Year, now.Month, 1);
            var today = DateOnly.FromDateTime(now);

            var bs = Reports.BalanceSheet(accounts, entries, today);
            var pnl = Reports.IncomeStatement(accounts, entries, monthStart, today);

            var top = Reports.Balances(accounts, entries)
                .Where(b => b.Natural != 0 && b.Account.Type is AccountType.Asset or AccountType.Liability)
                .OrderByDescending(b => Math.Abs(b.Natural))
                .Take(6)
                .Select(b => b.ToDto())
                .ToList();

            var dto = new DashboardDto(
                NetWorth: Money.Round(bs.TotalAssets - bs.TotalLiabilities),
                TotalAssets: bs.TotalAssets,
                TotalLiabilities: bs.TotalLiabilities,
                IncomeThisMonth: pnl.TotalIncome,
                ExpensesThisMonth: pnl.TotalExpenses,
                NetIncomeThisMonth: pnl.NetIncome,
                AccountCount: accounts.Count,
                EntryCount: entries.Count,
                TopAccounts: top);
            return Results.Ok(dto);
        });
    }

    private static async Task<(List<Account> accounts, List<JournalEntry> entries)> LoadAsync(
        LedgerDbContext db, Guid userId)
    {
        var accounts = await db.Accounts.Where(a => a.UserId == userId).ToListAsync();
        var entries = await db.Entries.Include(e => e.Postings).Where(e => e.UserId == userId).ToListAsync();
        return (accounts, entries);
    }
}
