using Rebtel.Assignment.MainTask.Domain.Common;
using Rebtel.Assignment.MainTask.Domain.Exceptions;

namespace Rebtel.Assignment.MainTask.Application.Common;

/// <summary>
/// Bridges domain invariants (entities and value objects throw <see cref="DomainException"/>
/// from constructors and methods) to the <see cref="Result{T}"/> returned by MediatR handlers.
/// </summary>
public static class DomainResult
{
    /// <summary>
    /// Executes <paramref name="func"/> and wraps its value in a successful <see cref="Result{T}"/>.
    /// A <see cref="DomainException"/> becomes a failed result.
    /// </summary>
    public static Result<T> Try<T>(Func<T> func)
    {
        try
        {
            return func();
        }
        catch (DomainException ex)
        {
            return Errors.From(ex);
        }
    }

    /// <summary>
    /// Executes <paramref name="action"/> and returns <c>null</c> on success.
    /// A <see cref="DomainException"/> is returned as an <see cref="Error"/>.
    /// </summary>
    public static Error? Try(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (DomainException ex)
        {
            return Errors.From(ex);
        }
    }
}
