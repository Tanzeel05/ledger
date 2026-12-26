namespace Ledger.Domain;

/// <summary>
/// Thrown when an operation would violate a bookkeeping invariant — an
/// unbalanced entry, a posting that is neither a debit nor a credit, and so on.
/// The whole point of the domain layer is that an invalid journal entry simply
/// cannot be constructed.
/// </summary>
public sealed class DoubleEntryException : Exception
{
    public DoubleEntryException(string message) : base(message) { }
}
