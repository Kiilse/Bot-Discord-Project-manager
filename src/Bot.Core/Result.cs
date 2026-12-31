using System.Diagnostics.CodeAnalysis;

namespace Bot.Core;

/// <summary>The outcome of something that can fail for an expected reason: a value or an error, never both.</summary>
public sealed class Result<T> where T : notnull
{
    private Result(T? value, string? error)
    {
        Value = value;
        Error = error;
    }

    [MemberNotNullWhen(true, nameof(Value))]
    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => Error is null;

    public T? Value { get; }

    public string? Error { get; }

    public static Result<T> Success(T value) => new(value, null);

    public static Result<T> Failure(string error) => new(default, error);
}
