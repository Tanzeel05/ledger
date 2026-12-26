namespace Ledger.Domain;

public sealed record AccountBalance(Account Account, decimal Debit, decimal Credit)
{
    /// <summary>Raw debit − credit.</summary>
    public decimal Signed => Money.Round(Debit - Credit);

    /// <summary>Balance expressed as a positive number for the account's normal side.</summary>
    public decimal Natural => Money.Round(Account.Type.NaturalBalance(Debit - Credit));
}

public sealed record TrialBalanceRow(Account Account, decimal Debit, decimal Credit);

public sealed record TrialBalance(IReadOnlyList<TrialBalanceRow> Rows, decimal TotalDebit, decimal TotalCredit)
{
    /// <summary>The fundamental check: across the whole ledger, debits equal credits.</summary>
    public bool IsBalanced => Money.AreEqual(TotalDebit, TotalCredit);
}

public sealed record IncomeStatementLine(Account Account, decimal Amount);

public sealed record IncomeStatement(
    IReadOnlyList<IncomeStatementLine> Income,
    IReadOnlyList<IncomeStatementLine> Expenses,
    DateOnly From,
    DateOnly To)
{
    public decimal TotalIncome => Money.Round(Income.Sum(l => l.Amount));
    public decimal TotalExpenses => Money.Round(Expenses.Sum(l => l.Amount));
    public decimal NetIncome => Money.Round(TotalIncome - TotalExpenses);
}

public sealed record BalanceSheet(
    IReadOnlyList<AccountBalance> Assets,
    IReadOnlyList<AccountBalance> Liabilities,
    IReadOnlyList<AccountBalance> Equity,
    decimal RetainedEarnings,
    DateOnly AsOf)
{
    public decimal TotalAssets => Money.Round(Assets.Sum(a => a.Natural));
    public decimal TotalLiabilities => Money.Round(Liabilities.Sum(a => a.Natural));
    public decimal TotalEquity => Money.Round(Equity.Sum(a => a.Natural) + RetainedEarnings);

    /// <summary>The accounting equation: Assets = Liabilities + Equity (incl. retained earnings).</summary>
    public bool IsBalanced => Money.AreEqual(TotalAssets, TotalLiabilities + TotalEquity);
}

/// <summary>
/// Pure financial-report calculators. Every figure is derived from journal
/// entries and accounts handed in by the caller — there is no hidden state, so
/// the same inputs always yield the same reports, and the invariants
/// (trial balance balances; balance sheet satisfies the accounting equation)
/// hold by construction. This mirrors the "pure, tested core" approach.
/// </summary>
public static class Reports
{
    private static Dictionary<Guid, (decimal Debit, decimal Credit)> Totals(IEnumerable<JournalEntry> entries)
    {
        var map = new Dictionary<Guid, (decimal Debit, decimal Credit)>();
        foreach (var entry in entries)
        {
            foreach (var p in entry.Postings)
            {
                var cur = map.GetValueOrDefault(p.AccountId);
                map[p.AccountId] = (cur.Debit + p.Debit, cur.Credit + p.Credit);
            }
        }
        return map;
    }

    public static IReadOnlyList<AccountBalance> Balances(
        IEnumerable<Account> accounts, IEnumerable<JournalEntry> entries)
    {
        var totals = Totals(entries);
        return accounts
            .Select(a =>
            {
                var t = totals.GetValueOrDefault(a.Id);
                return new AccountBalance(a, Money.Round(t.Debit), Money.Round(t.Credit));
            })
            .ToList();
    }

    public static TrialBalance TrialBalance(IEnumerable<Account> accounts, IEnumerable<JournalEntry> entries)
    {
        var totals = Totals(entries);
        var rows = new List<TrialBalanceRow>();
        decimal totalDebit = 0, totalCredit = 0;
        foreach (var account in accounts)
        {
            var t = totals.GetValueOrDefault(account.Id);
            var net = t.Debit - t.Credit;
            // Present each account on the side its net balance falls.
            var debit = net > 0 ? net : 0;
            var credit = net < 0 ? -net : 0;
            if (debit == 0 && credit == 0) continue;
            rows.Add(new TrialBalanceRow(account, Money.Round(debit), Money.Round(credit)));
            totalDebit += debit;
            totalCredit += credit;
        }
        return new TrialBalance(rows, Money.Round(totalDebit), Money.Round(totalCredit));
    }

    public static IncomeStatement IncomeStatement(
        IEnumerable<Account> accounts, IEnumerable<JournalEntry> entries, DateOnly from, DateOnly to)
    {
        var inPeriod = entries.Where(e => e.Date >= from && e.Date <= to).ToList();
        var balances = Balances(accounts, inPeriod);

        var income = balances
            .Where(b => b.Account.Type == AccountType.Income && b.Natural != 0)
            .Select(b => new IncomeStatementLine(b.Account, b.Natural))
            .ToList();
        var expenses = balances
            .Where(b => b.Account.Type == AccountType.Expense && b.Natural != 0)
            .Select(b => new IncomeStatementLine(b.Account, b.Natural))
            .ToList();

        return new IncomeStatement(income, expenses, from, to);
    }

    public static BalanceSheet BalanceSheet(
        IEnumerable<Account> accounts, IEnumerable<JournalEntry> entries, DateOnly asOf)
    {
        var accountList = accounts.ToList();
        var upto = entries.Where(e => e.Date <= asOf).ToList();
        var balances = Balances(accountList, upto);

        List<AccountBalance> Of(AccountType type) =>
            balances.Where(b => b.Account.Type == type && b.Natural != 0).ToList();

        // Income and expenses close into equity as retained earnings.
        var netIncome = Money.Round(
            balances.Where(b => b.Account.Type == AccountType.Income).Sum(b => b.Natural)
            - balances.Where(b => b.Account.Type == AccountType.Expense).Sum(b => b.Natural));

        return new BalanceSheet(Of(AccountType.Asset), Of(AccountType.Liability), Of(AccountType.Equity), netIncome, asOf);
    }
}
