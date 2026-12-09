using Rebtel.Assignment.MainTask.Domain.Common;

namespace Rebtel.Assignment.MainTask.Application.Common;

/// <summary>
/// Centralized pagination validation and defaulting used by all query handlers.
/// A limit of 0 (the proto3 default for an omitted field) means "use the endpoint's default";
/// otherwise the limit must be within [1..<see cref="MaxLimit"/>] and the offset must be &gt;= 0.
/// </summary>
public static class Pagination
{
    public const int DefaultLimit = 20;
    public const int MaxLimit = 100;

    /// <summary>
    /// Validates the raw values and resolves the effective limit.
    /// Returns either an error, or the limit and offset to apply.
    /// </summary>
    public static Result<(int Limit, int Offset)> Resolve(int limit, int offset, int defaultLimit = DefaultLimit)
    {
        if (limit < 0 || limit > MaxLimit)
            return Errors.Validation($"Limit must be between 1 and {MaxLimit} (or omitted for the default).");
        if (offset < 0)
            return Errors.Validation("Offset must be zero or greater.");

        return (limit == 0 ? defaultLimit : limit, offset);
    }
}
