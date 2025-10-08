namespace Who.Application.Results;

public class Result<T> : BaseResult {
    public T? Value { get; }

    private Result(bool isSuccess, T? value, Failure? failures = null, string? message = null) : base(isSuccess, failures, message) {
        Value = value;
    }
    
    public static Result<T> Succeed(T value, string? message = null)
        => new(true, value, message: message);
    
    public new static Result<T> Fail(string? message = null)
        => new(false, default, Failure.Unexpected(), message);
    
    public new static Result<T> Fail(Failure failure, string? message = null)
        => new(false, default, failure, message);
}
