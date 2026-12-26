namespace Ledger.Domain;

/// <summary>
/// A journal entry — the atomic, immutable unit of the ledger. It groups two or
/// more <see cref="Posting"/>s that MUST balance: total debits equal total
/// credits. This invariant is enforced in the constructor, so an unbalanced
/// entry can never exist in the system. Balances are never stored; they are
/// always derived by summing postings (see <see cref="Reports"/>), which means
/// the books can never silently drift out of balance.
/// </summary>
public sealed class JournalEntry
{
    private readonly List<Posting> _postings = new();

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid UserId { get; private set; }
    public DateOnly Date { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

    public IReadOnlyList<Posting> Postings => _postings;

    private JournalEntry() { } // EF

    public JournalEntry(Guid userId, DateOnly date, string description, IEnumerable<Posting> postings)
    {
        if (userId == Guid.Empty)
            throw new DoubleEntryException("A journal entry must belong to a user.");

        var lines = postings?.ToList() ?? new List<Posting>();
        if (lines.Count < 2)
            throw new DoubleEntryException("A journal entry needs at least two postings.");

        var totalDebit = Money.Round(lines.Sum(p => p.Debit));
        var totalCredit = Money.Round(lines.Sum(p => p.Credit));
        if (totalDebit == 0)
            throw new DoubleEntryException("A journal entry must move a non-zero amount.");
        if (!Money.AreEqual(totalDebit, totalCredit))
            throw new DoubleEntryException(
                $"Entry does not balance: debits {totalDebit:0.00} ≠ credits {totalCredit:0.00}.");

        UserId = userId;
        Date = date;
        Description = (description ?? string.Empty).Trim();
        _postings = lines;
    }

    public decimal Total => Money.Round(_postings.Sum(p => p.Debit));
}
