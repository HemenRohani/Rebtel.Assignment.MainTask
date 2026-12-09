using Google.Protobuf.WellKnownTypes;
using Rebtel.Assignment.MainTask.Domain.Exceptions;

namespace Rebtel.Assignment.MainTask.Service.Services;

internal static class GrpcMappingHelpers
{
    public static Guid ParseRequiredGuid(string value, string fieldName)
    {
        if (!Guid.TryParse(value, out var parsed) || parsed == Guid.Empty)
        {
            throw new DomainValidationException($"'{fieldName}' must be a valid non-empty GUID.");
        }

        return parsed;
    }

    public static Guid? ParseOptionalGuid(string? value, bool hasValue, string fieldName)
    {
        if (!hasValue || string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return ParseRequiredGuid(value, fieldName);
    }

    public static Timestamp ToTimestamp(DateTime utcDateTime) =>
        Timestamp.FromDateTime(DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc));
}
