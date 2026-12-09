using System.Diagnostics.CodeAnalysis;

namespace Rebtel.Assignment.MainTask.Domain.Common;

/// <summary>
/// A discriminated union representing either a successful value or an error.
/// Used to replace exception-based control flow for expected business failures.
/// </summary>
public sealed class Result<T>
{
    private readonly T? _value;
    private readonly Error? _error;

    private Result(T value)
    {
        IsSuccess = true;
        _value = value;
    }

    private Result(Error error)
    {
        IsSuccess = false;
        _error = error;
    }

    [MemberNotNullWhen(true, nameof(_value))]
    [MemberNotNullWhen(false, nameof(_error))]
    public bool IsSuccess { get; }

    [MemberNotNullWhen(true, nameof(_error))]
    [MemberNotNullWhen(false, nameof(_value))]
    public bool IsFailure => !IsSuccess;

    public T Value => IsSuccess
        ? _value
        : throw new InvalidOperationException($"Cannot access Value on a failed result. Error: {Error}");

    public Error Error => IsFailure
        ? _error
        : throw new InvalidOperationException("Cannot access Error on a successful result.");

    public static Result<T> Success(T value) => new(value);
    public static Result<T> Failure(Error error) => new(error);

    public TResult Match<TResult>(Func<T, TResult> onSuccess, Func<Error, TResult> onFailure)
        => IsSuccess ? onSuccess(_value) : onFailure(_error);

    public async Task<TResult> MatchAsync<TResult>(
        Func<T, Task<TResult>> onSuccess,
        Func<Error, Task<TResult>> onFailure)
        => IsSuccess
            ? await onSuccess(_value).ConfigureAwait(false)
            : await onFailure(_error).ConfigureAwait(false);

    public static implicit operator Result<T>(T value) => Success(value);
    public static implicit operator Result<T>(Error error) => Failure(error);

    public override string ToString() => IsSuccess
        ? $"Result.Success({_value})"
        : $"Result.Failure({_error})";
}

/// <summary>
/// Non-generic Result for void operations (no return value).
/// </summary>
public sealed class Result
{
    private readonly Error? _error;

    private Result() { IsSuccess = true; }
    private Result(Error error) { IsSuccess = false; _error = error; }

    [MemberNotNullWhen(false, nameof(_error))]
    public bool IsSuccess { get; }

    [MemberNotNullWhen(true, nameof(_error))]
    public bool IsFailure => !IsSuccess;

    public Error Error => IsFailure
        ? _error
        : throw new InvalidOperationException("Cannot access Error on a successful result.");

    public static Result Success() => new();
    public static Result Failure(Error error) => new(error);
    public static Result<T> Success<T>(T value) => Result<T>.Success(value);
    public static Result<T> Failure<T>(Error error) => Result<T>.Failure(error);

    public override string ToString() => IsSuccess
        ? "Result.Success()"
        : $"Result.Failure({_error})";
}