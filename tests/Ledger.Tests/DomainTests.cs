using FluentAssertions;
using Ledger.Domain;

namespace Ledger.Tests;

public class PostingTests
{
    [Fact]
    public void Posting_rejects_negative_amounts()
    {
        var act = () => new Posting(Guid.NewGuid(), -5, 0);
        act.Should().Throw<DoubleEntryException>();
    }

    [Fact]
    public void Posting_rejects_both_debit_and_credit()
    {
        var act = () => new Posting(Guid.NewGuid(), 5, 5);
        act.Should().Throw<DoubleEntryException>();
    }

    [Fact]
    public void Posting_rejects_zero_amount()
    {
        var act = () => new Posting(Guid.NewGuid(), 0, 0);
        act.Should().Throw<DoubleEntryException>();
    }

    [Fact]
    public void Posting_rounds_to_cents()
    {
        Posting.AsDebit(Guid.NewGuid(), 10.005m).Debit.Should().Be(10.00m); // banker's rounding
        Posting.AsDebit(Guid.NewGuid(), 10.015m).Debit.Should().Be(10.02m);
    }
}

public class JournalEntryTests
{
    private static readonly Guid User = Guid.NewGuid();

    [Fact]
    public void Balanced_entry_is_accepted()
    {
        var cash = Guid.NewGuid();
        var sales = Guid.NewGuid();
        var entry = new JournalEntry(User, new DateOnly(2026, 1, 1), "Sale",
            new[] { Posting.AsDebit(cash, 100), Posting.AsCredit(sales, 100) });
        entry.Total.Should().Be(100m);
        entry.Postings.Should().HaveCount(2);
    }

    [Fact]
    public void Unbalanced_entry_is_rejected()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var act = () => new JournalEntry(User, new DateOnly(2026, 1, 1), "bad",
            new[] { Posting.AsDebit(a, 100), Posting.AsCredit(b, 90) });
        act.Should().Throw<DoubleEntryException>().WithMessage("*does not balance*");
    }

    [Fact]
    public void Entry_needs_at_least_two_postings()
    {
        var act = () => new JournalEntry(User, new DateOnly(2026, 1, 1), "x",
            new[] { Posting.AsDebit(Guid.NewGuid(), 100) });
        act.Should().Throw<DoubleEntryException>();
    }

    [Fact]
    public void Multi_line_split_entry_balances()
    {
        var cash = Guid.NewGuid();
        var food = Guid.NewGuid();
        var tax = Guid.NewGuid();
        var entry = new JournalEntry(User, new DateOnly(2026, 1, 2), "Groceries + tax",
            new[] { Posting.AsDebit(food, 90), Posting.AsDebit(tax, 10), Posting.AsCredit(cash, 100) });
        entry.Total.Should().Be(100m);
    }
}

public class AccountTypeTests
{
    [Theory]
    [InlineData(AccountType.Asset, NormalSide.Debit)]
    [InlineData(AccountType.Expense, NormalSide.Debit)]
    [InlineData(AccountType.Liability, NormalSide.Credit)]
    [InlineData(AccountType.Equity, NormalSide.Credit)]
    [InlineData(AccountType.Income, NormalSide.Credit)]
    public void Normal_sides_are_correct(AccountType type, NormalSide side)
    {
        type.NormalSide().Should().Be(side);
    }

    [Fact]
    public void Natural_balance_flips_sign_for_credit_accounts()
    {
        // A credit-normal account with net debit−credit of −100 has a +100 natural balance.
        AccountType.Income.NaturalBalance(-100).Should().Be(100);
        AccountType.Asset.NaturalBalance(100).Should().Be(100);
    }
}

public class ReportsTests
{
    private static readonly Guid User = Guid.NewGuid();

    // A tiny but complete set of books:
    //   1. Owner invests $1,000 cash.               Dr Cash 1000 / Cr Equity 1000
    //   2. Buy inventory for $400 cash.             Dr Inventory 400 / Cr Cash 400
    //   3. Sell goods for $600 cash.                Dr Cash 600 / Cr Sales 600
    //   4. Pay $150 rent.                           Dr Rent 150 / Cr Cash 150
    private static (List<Account> accounts, List<JournalEntry> entries) Books()
    {
        var cash = new Account(User, "Cash", AccountType.Asset);
        var inventory = new Account(User, "Inventory", AccountType.Asset);
        var equity = new Account(User, "Owner Equity", AccountType.Equity);
        var sales = new Account(User, "Sales", AccountType.Income);
        var rent = new Account(User, "Rent", AccountType.Expense);

        var entries = new List<JournalEntry>
        {
            new(User, new DateOnly(2026, 1, 1), "Invest",
                new[] { Posting.AsDebit(cash.Id, 1000), Posting.AsCredit(equity.Id, 1000) }),
            new(User, new DateOnly(2026, 1, 2), "Buy inventory",
                new[] { Posting.AsDebit(inventory.Id, 400), Posting.AsCredit(cash.Id, 400) }),
            new(User, new DateOnly(2026, 1, 3), "Sale",
                new[] { Posting.AsDebit(cash.Id, 600), Posting.AsCredit(sales.Id, 600) }),
            new(User, new DateOnly(2026, 1, 4), "Rent",
                new[] { Posting.AsDebit(rent.Id, 150), Posting.AsCredit(cash.Id, 150) }),
        };
        return (new List<Account> { cash, inventory, equity, sales, rent }, entries);
    }

    [Fact]
    public void Trial_balance_always_balances()
    {
        var (accounts, entries) = Books();
        var tb = Reports.TrialBalance(accounts, entries);
        tb.IsBalanced.Should().BeTrue();
        tb.TotalDebit.Should().Be(tb.TotalCredit);
    }

    [Fact]
    public void Cash_balance_is_derived_correctly()
    {
        var (accounts, entries) = Books();
        var cash = accounts.First(a => a.Name == "Cash");
        var balance = Reports.Balances(accounts, entries).First(b => b.Account.Id == cash.Id);
        // 1000 - 400 + 600 - 150 = 1050
        balance.Natural.Should().Be(1050m);
    }

    [Fact]
    public void Income_statement_computes_net_income()
    {
        var (accounts, entries) = Books();
        var pnl = Reports.IncomeStatement(accounts, entries, new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31));
        pnl.TotalIncome.Should().Be(600m);
        pnl.TotalExpenses.Should().Be(150m);
        pnl.NetIncome.Should().Be(450m);
    }

    [Fact]
    public void Balance_sheet_satisfies_accounting_equation()
    {
        var (accounts, entries) = Books();
        var bs = Reports.BalanceSheet(accounts, entries, new DateOnly(2026, 1, 31));
        // Assets: cash 1050 + inventory 400 = 1450
        bs.TotalAssets.Should().Be(1450m);
        // Equity 1000 + retained earnings (net income) 450 = 1450
        bs.TotalEquity.Should().Be(1450m);
        bs.TotalLiabilities.Should().Be(0m);
        bs.IsBalanced.Should().BeTrue();
    }

    [Fact]
    public void Income_statement_respects_period_boundaries()
    {
        var (accounts, entries) = Books();
        // Period that excludes the sale (Jan 3) and rent (Jan 4).
        var pnl = Reports.IncomeStatement(accounts, entries, new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 2));
        pnl.TotalIncome.Should().Be(0m);
        pnl.NetIncome.Should().Be(0m);
    }
}
