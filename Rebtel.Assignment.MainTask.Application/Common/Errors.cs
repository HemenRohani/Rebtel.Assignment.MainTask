using Rebtel.Assignment.MainTask.Domain.Common;
using Rebtel.Assignment.MainTask.Domain.Exceptions;

namespace Rebtel.Assignment.MainTask.Application.Common;

/// <summary>
/// Factory for creating domain errors with consistent naming conventions.
/// </summary>
public static class Errors
{
    public const string NotFoundCode = "ResourceNotFound";
    public const string ConflictCode = "BusinessRuleConflict";
    public const string ValidationCode = "ValidationError";
    public const string InternalCode = "InternalError";

    public static Error NotFound(string code, string message)
        => new(code, message, ErrorType.NotFound);

    public static Error NotFound(string message)
        => new(NotFoundCode, message, ErrorType.NotFound);

    public static Error Conflict(string code, string message)
        => new(code, message, ErrorType.Conflict);

    public static Error Conflict(string message)
        => new(ConflictCode, message, ErrorType.Conflict);

    public static Error Validation(string code, string message)
        => new(code, message, ErrorType.Validation);

    public static Error Validation(string message)
        => new(ValidationCode, message, ErrorType.Validation);

    public static Error Internal(string code, string message)
        => new(code, message, ErrorType.Internal);

    /// <summary>
    /// The single translation from a domain exception to an <see cref="Error"/>.
    /// Used both by <see cref="DomainResult"/> and by the gRPC exception interceptor,
    /// so the two paths can never disagree.
    /// </summary>
    public static Error From(DomainException exception) => exception.ErrorType switch
    {
        ErrorType.NotFound => NotFound(exception.Message),
        ErrorType.Validation => Validation(exception.Message),
        ErrorType.Conflict => Conflict(exception.Message),
        _ => new Error(InternalCode, exception.Message, exception.ErrorType)
    };
}
