namespace Ledger.Domain;

/// <summary>
/// Money helpers. Amounts are plain <see cref="decimal"/> everywhere (never
/// float — binary floating point can't represent 0.10 exactly, which is
/// unacceptable for money). All amounts are rounded to 2 dp using banker's
/// rounding at the boundaries where they enter the system.
/// </summary>
public static class Money
{
    public static decimal Round(decimal amount) => Math.Round(amount, 2, MidpointRounding.ToEven);

    public static bool IsEffectivelyZero(decimal amount) => Math.Abs(amount) < 0.005m;

    /// <summary>Two money amounts are equal if they agree to the cent.</summary>
    public static bool AreEqual(decimal a, decimal b) => IsEffectivelyZero(Round(a) - Round(b));
}
