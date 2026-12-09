namespace Rebtel.Assignment.MainTask.Domain.Common;

/// <summary>
/// A page of results. <see cref="Limit"/> and <see cref="Offset"/> are the values
/// actually applied (after defaults), so callers can echo them back to clients.
/// </summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int Limit = 0, int Offset = 0);
