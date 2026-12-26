namespace Ledger.Domain;

/// <summary>
/// An account in the chart of accounts, owned by a user. Carries no stored
/// balance — balances are always derived from postings so they cannot drift.
/// </summary>
public sealed class Account
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid UserId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Code { get; private set; } = string.Empty;
    public AccountType Type { get; private set; }
    public string Currency { get; private set; } = "USD";
    public bool Archived { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

    private Account() { } // EF

    public Account(Guid userId, string name, AccountType type, string code = "", string currency = "USD")
    {
        if (userId == Guid.Empty) throw new DoubleEntryException("An account must belong to a user.");
        if (string.IsNullOrWhiteSpace(name)) throw new DoubleEntryException("An account needs a name.");

        UserId = userId;
        Name = name.Trim();
        Type = type;
        Code = (code ?? string.Empty).Trim();
        Currency = string.IsNullOrWhiteSpace(currency) ? "USD" : currency.Trim().ToUpperInvariant();
    }

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new DoubleEntryException("An account needs a name.");
        Name = name.Trim();
    }

    public void SetArchived(bool archived) => Archived = archived;
}
