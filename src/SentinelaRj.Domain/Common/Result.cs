namespace SentinelaRj.Domain.Common;

public sealed class Result<T>
{
    private readonly T? _value;

    private Result(T value)
    {
        IsSuccess = true;
        _value = value;
        Error = null;
    }

    private Result(DomainError error)
    {
        IsSuccess = false;
        _value = default;
        Error = error ?? throw new ArgumentNullException(nameof(error));
    }

    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException($"Não é possível acessar Value quando o resultado é falha ({Error?.Code}).");

    public DomainError? Error { get; }

    public static Result<T> Success(T value) => new(value);

    public static Result<T> Failure(DomainError error) => new(error);

    public TResult Match<TResult>(Func<T, TResult> onSuccess, Func<DomainError, TResult> onFailure) =>
        IsSuccess ? onSuccess(_value!) : onFailure(Error!);
}
