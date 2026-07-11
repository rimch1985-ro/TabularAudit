using TabularAudit.Domain.ValueObjects;

namespace TabularAudit.Application.Rules;

/// <summary>
/// Shared "is this cell empty" check used by every rule that must ignore blank values and defer
/// to <c>required</c> for flagging them (avoids duplicate findings for the same missing value).
/// <c>emptyValues</c> matching is case-insensitive (H-04): enterprise CSV/Excel exports mix
/// "NULL", "null", "Null" interchangeably to mean the same thing.
/// </summary>
public static class EmptyValueChecker
{
    public static bool IsEmpty(string? rawValue, AuditSettings settings)
    {
        var value = NormalizedValue(rawValue, settings);
        return string.IsNullOrEmpty(value) || settings.Values.EmptyValues.Contains(value, StringComparer.OrdinalIgnoreCase);
    }

    public static string? NormalizedValue(string? rawValue, AuditSettings settings) =>
        settings.Values.Trim ? rawValue?.Trim() : rawValue;
}
