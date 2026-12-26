namespace Ledger.Domain;

/// <summary>
/// The five fundamental account classifications of double-entry bookkeeping.
/// An account's <em>normal balance</em> is the side (debit or credit) on which
/// increases are recorded; it also fixes the sign convention used when a raw
/// debit-minus-credit figure is reported as a positive "balance" for that
/// account. Assets and Expenses are debit-normal; Liabilities, Equity and
/// Income are credit-normal. These rules are the bedrock the reports rely on.
/// </summary>
public enum AccountType
{
    Asset,
    Liability,
    Equity,
    Income,
    Expense,
}

public enum NormalSide
{
    Debit,
    Credit,
}

public static class AccountTypeExtensions
{
    public static NormalSide NormalSide(this AccountType type) => type switch
    {
        AccountType.Asset => Domain.NormalSide.Debit,
        AccountType.Expense => Domain.NormalSide.Debit,
        AccountType.Liability => Domain.NormalSide.Credit,
        AccountType.Equity => Domain.NormalSide.Credit,
        AccountType.Income => Domain.NormalSide.Credit,
        _ => throw new ArgumentOutOfRangeException(nameof(type)),
    };

    /// <summary>
    /// Converts a raw (debit − credit) figure into the account's natural
    /// balance, so a debit-normal account reports a positive number when it
    /// carries a debit balance and a credit-normal account does likewise.
    /// </summary>
    public static decimal NaturalBalance(this AccountType type, decimal debitMinusCredit) =>
        type.NormalSide() == Domain.NormalSide.Debit ? debitMinusCredit : -debitMinusCredit;

    /// <summary>Income and Expense are the temporary (period) accounts that roll into net income.</summary>
    public static bool IsIncomeStatementAccount(this AccountType type) =>
        type is AccountType.Income or AccountType.Expense;
}
