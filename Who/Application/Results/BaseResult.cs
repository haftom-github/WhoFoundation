namespace Who.Application.Results;

public class BaseResult {
    public bool IsSuccess { get; protected set; }
    
    public Failure? Failure { get; protected set; }
    public string? Message { get; protected set; }
    
    protected BaseResult(bool isSuccess, Failure? failures = null, string? message = null) {
        IsSuccess = isSuccess;
        Failure = failures;
        Message = message;
    }
    
    public static BaseResult Succeed(string? message = null)
        => new(true, message: message);
    
    public static BaseResult Fail(string? message = null)
        => new(false, new Failure(".Unexpected"), message);
    
    public static BaseResult Fail(Failure failures, string? message = null)
        => new(false, failures, message);
    
    public static T FailAs<T>(string? message = null) where T : BaseResult {
        return typeof(T)
                   .GetMethod("Failure", [typeof(ErrorType), typeof(string)])
                   ?.Invoke(null, [message]) as T
               ?? throw new InvalidOperationException();
    }
    
    public static T FailAs<T>(List<Failure> failures, string? message = null) where T : BaseResult {
        return typeof(T)
                   .GetMethod("Failure", [typeof(ErrorType), typeof(List<Failure>), typeof(string)])
                   ?.Invoke(null, [failures, message]) as T
               ?? throw new InvalidOperationException();
    }
}