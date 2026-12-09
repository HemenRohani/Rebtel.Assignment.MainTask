using Rebtel.Assignment.MainTask.Domain.Common;

namespace Rebtel.Assignment.MainTask.Application.Common;

/// <summary>
/// Centralized pagination validation and defaulting used by all query handlers.
/// Ensures every endpoint applies the same rules: limit treated as 0 = use default,
/// then clamped to [1..100]; offset must be &gt;= 0.
/// </summary>
public static class Pagination
{
    public const int DefaultLimit = 20;
    public const int MaxLimit = 100;

    /// <summary>
    /// Validates <paramref name="limit"/> and <paramref name="offset"/>, returning a
    /// failure <see cref="Result"/> when the values are out of range.
    /// A limit of 0 (the proto3 default) is treated as "use <paramref name="defaultLimit"/>".
    /// </summary>
    public static Error? Validate(int limit, int offset, int defaultLimit = DefaultLimit)
    {
        if (limit < 0 || limit > MaxLimit)
            return Errors.Validation($"Limit must be between 0 and {MaxLimit}.");
        if (offset < 0)
            return Errors.Validation("Offset must be zero or greater.");

        return null;
    }

    /// <summary>
    /// Returns the effective limit after applying the default for 0.
    ///
    /// </summary>
    public static int EffectiveLimit(int limit, int defaultLimit = DefaultLimit)
        => limit == 0 ? defaultLimit : limit;
}