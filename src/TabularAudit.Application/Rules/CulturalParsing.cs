using System.Globalization;
using TabularAudit.Domain.Errors;

namespace TabularAudit.Application.Rules;

/// <summary>
/// Shared culture-aware parsing for rules that need it (<c>date</c> without an explicit
/// <c>format</c>, <c>min</c>/<c>max</c>, <c>number</c>/<c>integer</c>/<c>decimal</c>). An invalid
/// <c>settings.culture</c> is a rules/config problem, not a data problem — it always surfaces as
/// <see cref="TabularAuditException"/> (technical/execution error, exit code 2), never a data
/// finding. The exact decimal/thousands separators used come from .NET's <see cref="CultureInfo"/>
/// data for the given culture name — see <c>docs/rules-schema.md</c> for what that means in
/// practice for a given culture.
/// </summary>
public static class CulturalParsing
{
    // No AllowDecimalPoint: integers must not contain the culture's decimal separator at all,
    // not even as a trailing ".0" — see IntegerRule for the rationale.
    private const NumberStyles IntegerStyle =
        NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite | NumberStyles.AllowLeadingSign | NumberStyles.AllowThousands;

    public static CultureInfo ResolveCulture(string cultureName)
    {
        try
        {
            return CultureInfo.GetCultureInfo(cultureName);
        }
        catch (CultureNotFoundException ex)
        {
            throw new TabularAuditException($"Invalid culture '{cultureName}' in settings.culture.", ex);
        }
    }

    public static bool TryParseDecimal(string value, CultureInfo culture, out decimal result) =>
        decimal.TryParse(value, NumberStyles.Number, culture, out result);

    public static bool TryParseInteger(string value, CultureInfo culture, out long result) =>
        long.TryParse(value, IntegerStyle, culture, out result);
}
