namespace PaymentLedger.Domain.Common;

public class Result
{
    private static readonly Result SuccessResult = new(null);
    private readonly Error? _error;

    protected Result(Error? error) => _error = error;

    public bool IsSuccess => _error is null;

    public bool IsFailure => !IsSuccess;

    public Error Error => _error ?? throw new InvalidOperationException("A successful result does not have an error.");

    public static Result Success() => SuccessResult;

    public static Result<TValue> Success<TValue>(TValue value) => new(value);

    public static Result Failure(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new Result(error);
    }

    public static implicit operator Result(Error error) => Failure(error);
}

public sealed class Result<TValue> : Result
{
    private readonly TValue? _value;

    internal Result(TValue value)
        : base(null) => _value = value;

    private Result(Error error)
        : base(error ?? throw new ArgumentNullException(nameof(error)))
    {
    }

    public TValue Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException($"A failed result does not have a value (error: {Error.Code}).");

    public static implicit operator Result<TValue>(TValue value) => new(value);

    public static implicit operator Result<TValue>(Error error) => new(error);
}
