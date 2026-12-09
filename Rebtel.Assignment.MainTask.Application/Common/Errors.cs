using Rebtel.Assignment.MainTask.Domain.Common;

namespace Rebtel.Assignment.MainTask.Application.Common;

/// <summary>
/// Factory for creating domain errors with consistent naming conventions.
/// </summary>
public static class Errors
{
    public static Error NotFound(string code, string message)
        => new(code, message, ErrorType.NotFound);

    public static Error NotFound(string message)
        => new("ResourceNotFound", message, ErrorType.NotFound);

    public static Error Conflict(string code, string message)
        => new(code, message, ErrorType.Conflict);

    public static Error Conflict(string message)
        => new("BusinessRuleConflict", message, ErrorType.Conflict);

    public static Error Validation(string code, string message)
        => new(code, message, ErrorType.Validation);

    public static Error Validation(string message)
        => new("ValidationError", message, ErrorType.Validation);

    public static Error Internal(string code, string message)
        => new(code, message, ErrorType.Internal);
}