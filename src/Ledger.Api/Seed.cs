using Ledger.Api.Auth;
using Ledger.Api.Data;
using Ledger.Domain;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Api;

/// <summary>Idempotent demo seed: a demo user with a realistic chart of accounts
/// and a few months of balanced journal entries so the dashboard and reports are
/// populated on first run.</summary>
public static class Seed
{
    public const string DemoEmail = "demo@ledger.dev";
    public const string DemoPassword = "password123";

    public static async Task RunAsync(LedgerDbContext db)
    {
        if (await db.Users.AnyAsync(u => u.Email == DemoEmail)) return;

        var user = new AppUser { Name = "Demo User", Email = DemoEmail, PasswordHash = PasswordHasher.Hash(DemoPassword) };
        db.Users.Add(user);

        // Chart of accounts.
        var checking = new Account(user.Id, "Checking", AccountType.Asset, "1000");
        var savings = new Account(user.Id, "Savings", AccountType.Asset, "1010");
        var card = new Account(user.Id, "Credit Card", AccountType.Liability, "2000");
        var opening = new Account(user.Id, "Opening Balances", AccountType.Equity, "3000");
        var salary = new Account(user.Id, "Salary", AccountType.Income, "4000");
        var freelance = new Account(user.Id, "Freelance", AccountType.Income, "4010");
        var rent = new Account(user.Id, "Rent", AccountType.Expense, "5000");
        var groceries = new Account(user.Id, "Groceries", AccountType.Expense, "5010");
        var utilities = new Account(user.Id, "Utilities", AccountType.Expense, "5020");
        var dining = new Account(user.Id, "Dining Out", AccountType.Expense, "5030");
        db.Accounts.AddRange(checking, savings, card, opening, salary, freelance, rent, groceries, utilities, dining);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        var lastMonth = monthStart.AddMonths(-1);
        var twoMonths = monthStart.AddMonths(-2);

        void Add(DateOnly date, string desc, params Posting[] postings) =>
            db.Entries.Add(new JournalEntry(user.Id, date, desc, postings));

        // Opening balances.
        Add(twoMonths, "Opening balances",
            Posting.AsDebit(checking.Id, 4200), Posting.AsDebit(savings.Id, 8000),
            Posting.AsCredit(opening.Id, 12200));

        // Two prior months + current month of activity.
        foreach (var m in new[] { twoMonths, lastMonth, monthStart })
        {
            Add(m.AddDays(0), "Monthly salary",
                Posting.AsDebit(checking.Id, 5200), Posting.AsCredit(salary.Id, 5200));
            Add(m.AddDays(1), "Rent",
                Posting.AsDebit(rent.Id, 1800), Posting.AsCredit(checking.Id, 1800));
            Add(m.AddDays(3), "Utilities",
                Posting.AsDebit(utilities.Id, 190), Posting.AsCredit(checking.Id, 190));
            Add(m.AddDays(5), "Groceries (card)",
                Posting.AsDebit(groceries.Id, 520), Posting.AsCredit(card.Id, 520));
            Add(m.AddDays(9), "Dining out (card)",
                Posting.AsDebit(dining.Id, 240), Posting.AsCredit(card.Id, 240));
            Add(m.AddDays(12), "Pay down credit card",
                Posting.AsDebit(card.Id, 700), Posting.AsCredit(checking.Id, 700));
            Add(m.AddDays(15), "Move to savings",
                Posting.AsDebit(savings.Id, 800), Posting.AsCredit(checking.Id, 800));
        }

        // A freelance gig last month (split across two income sources shown as one).
        Add(lastMonth.AddDays(20), "Freelance project",
            Posting.AsDebit(checking.Id, 1500), Posting.AsCredit(freelance.Id, 1500));

        await db.SaveChangesAsync();
        Console.WriteLine($"[seed] demo account ready: {DemoEmail} / {DemoPassword}");
    }
}
