namespace Ledger.Domain;

/// <summary>
/// One line of a journal entry: an amount posted to a single account as either
/// a debit or a credit (never both, never neither). Immutable once created.
/// </summary>
public sealed class Posting
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid JournalEntryId { get; private set; }
    public Guid AccountId { get; private set; }
    public decimal Debit { get; private set; }
    public decimal Credit { get; private set; }

    private Posting() { } // EF

    public Posting(Guid accountId, decimal debit, decimal credit)
    {
        debit = Money.Round(debit);
        credit = Money.Round(credit);

        if (debit < 0 || credit < 0)
            throw new DoubleEntryException("A posting amount cannot be negative.");
        if (debit > 0 && credit > 0)
            throw new DoubleEntryException("A posting is either a debit or a credit, not both.");
        if (debit == 0 && credit == 0)
            throw new DoubleEntryException("A posting must have a non-zero debit or credit.");
        if (accountId == Guid.Empty)
            throw new DoubleEntryException("A posting must reference an account.");

        AccountId = accountId;
        Debit = debit;
        Credit = credit;
    }

    /// <summary>Signed contribution to an account balance: debits add, credits subtract.</summary>
    public decimal SignedAmount => Debit - Credit;

    public static Posting AsDebit(Guid accountId, decimal amount) => new(accountId, amount, 0);
    public static Posting AsCredit(Guid accountId, decimal amount) => new(accountId, 0, amount);
}
