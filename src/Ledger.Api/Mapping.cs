using Ledger.Domain;
using Ledger.Shared;

namespace Ledger.Api;

/// <summary>Maps domain objects + report records to the wire DTOs in Ledger.Shared.</summary>
public static class Mapping
{
    public static AccountDto ToDto(this Account a) =>
        new(a.Id, a.Name, a.Code, a.Type.ToString(), a.Currency, a.Archived);

    public static JournalEntryDto ToDto(this JournalEntry e, IReadOnlyDictionary<Guid, Account> accounts)
    {
        var postings = e.Postings.Select(p =>
        {
            accounts.TryGetValue(p.AccountId, out var acc);
            return new PostingDto(p.AccountId, acc?.Name ?? "(unknown)", acc?.Type.ToString() ?? "", p.Debit, p.Credit);
        }).ToList();
        return new JournalEntryDto(e.Id, e.Date, e.Description, e.Total, postings);
    }

    public static AccountBalanceDto ToDto(this AccountBalance b) =>
        new(b.Account.Id, b.Account.Name, b.Account.Type.ToString(), b.Account.Code, b.Natural);

    public static TrialBalanceDto ToDto(this TrialBalance tb) =>
        new(
            tb.Rows.Select(r => new TrialBalanceRowDto(r.Account.Id, r.Account.Name, r.Account.Type.ToString(), r.Debit, r.Credit)).ToList(),
            tb.TotalDebit, tb.TotalCredit, tb.IsBalanced);

    public static IncomeStatementDto ToDto(this IncomeStatement s) =>
        new(
            s.Income.Select(l => new ReportLineDto(l.Account.Id, l.Account.Name, l.Amount)).ToList(),
            s.Expenses.Select(l => new ReportLineDto(l.Account.Id, l.Account.Name, l.Amount)).ToList(),
            s.TotalIncome, s.TotalExpenses, s.NetIncome, s.From, s.To);

    public static BalanceSheetDto ToDto(this BalanceSheet bs) =>
        new(
            bs.Assets.Select(a => a.ToDto()).ToList(),
            bs.Liabilities.Select(a => a.ToDto()).ToList(),
            bs.Equity.Select(a => a.ToDto()).ToList(),
            bs.RetainedEarnings, bs.TotalAssets, bs.TotalLiabilities, bs.TotalEquity, bs.IsBalanced, bs.AsOf);
}
