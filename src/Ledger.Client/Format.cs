using System.Globalization;

namespace Ledger.Client;

public static class Format
{
    private static readonly CultureInfo Usd = CultureInfo.GetCultureInfo("en-US");

    public static string Money(decimal amount) => amount.ToString("C2", Usd);
    public static string Signed(decimal amount) => (amount >= 0 ? "" : "-") + Math.Abs(amount).ToString("C2", Usd);

    public static string BadgeClass(string type) => "badge badge-" + type.ToLowerInvariant();
    public static string PosNeg(decimal amount) => amount >= 0 ? "pos" : "neg";
}
