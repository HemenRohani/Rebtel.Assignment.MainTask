using Rebtel.Assignment.MainTask.Domain.Common;
using Rebtel.Assignment.MainTask.Domain.Exceptions;

namespace Rebtel.Assignment.MainTask.Application.Common;

/// <summary>
/// Bridges the gap between domain exceptions (thrown by entities/value objects)
/// and the Result pattern (returned by MediatR handlers).
///
/// Domain methods that can throw <see cref="DomainException"/> are wrapped so
/// every expected failure flows through <see cref="Result"/> consistently,
/// rather than some errors returning Result and others bubbling as exceptions.
/// </summary>
public static class DomainResult
{
    /// <summary>
    /// Executes <paramref name="func"/> and returns its value wrapped in <see cref="Result{T}.Success"/>.
    /// If a known <see cref="DomainException"/> is thrown, it is converted to a failure <see cref="Result{T}"/>.
    /// </summary>
    public static Result<T> Try<T>(Func<T> func)
    {
        try
        {
            return func();
        }
        catch (DomainValidationException ex)
        {
            return Errors.Validation(ex.Message);
        }
        catch (ConflictException ex)
        {
            return Errors.Conflict(ex.Message);
        }
        catch (NotFoundException ex)
        {
            return Errors.NotFound(ex.Message);
        }
    }

    /// <summary>
    /// Executes <paramref name="action"/> and returns <see cref="Result.Success()"/>.
    /// If a known <see cref="DomainException"/> is thrown, it is converted to a failure <see cref="Result"/>.
    /// </summary>
    public static Error? Try(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (DomainValidationException ex)
        {
            return Errors.Validation(ex.Message);
        }
        catch (ConflictException ex)
        {
            return Errors.Conflict(ex.Message);
        }
        catch (NotFoundException ex)
        {
            return Errors.NotFound(ex.Message);
        }
    }
}