using System.Globalization;
using System.Text.RegularExpressions;

namespace BankFlow.Application.Ai;

/// <summary>Checks shared by every feature that shows model output.</summary>
public static partial class ModelText
{
    /// <summary>True when every number in the reply also appears in the facts the model was given.</summary>
    public static bool NumbersComeFrom(string facts, string reply) => NumbersIn(reply).IsSubsetOf(NumbersIn(facts));

    public static bool ContainsLink(string text) => LinkPattern().IsMatch(text);

    /// <summary>Replaces control characters, which have no place in a sentence shown to a person.</summary>
    public static string SingleLine(string text) =>
        string.Concat(text.Select(ch => char.IsControl(ch) ? ' ' : ch)).Trim();

    private static HashSet<decimal> NumbersIn(string text) =>
        [.. NumberPattern().Matches(text).Select(m =>
            decimal.TryParse(m.Value.Replace(",", ""), CultureInfo.InvariantCulture, out var n) ? n : -1m)];

    [GeneratedRegex(@"\d+(?:,\d{3})*(?:\.\d+)?")]
    private static partial Regex NumberPattern();

    [GeneratedRegex(@"https?:\S*|www\.\S+|\S+@\S+|\b[\w-]+\.(?:com|net|org|io|co|info|biz|xyz|app|example)\b\S*", RegexOptions.IgnoreCase)]
    private static partial Regex LinkPattern();
}
