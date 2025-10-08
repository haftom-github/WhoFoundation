namespace Who.Application.Results;
public class Result : BaseResult {
    
    public new static Result Succeed(string? message = null)
        => new(true, message: message);
    
    private Result(bool isSuccess, Failure? failures = null, string? message = null) 
        : base(isSuccess, failures, message){}
    
    public new static Result Fail(string? message = null)
        => new(false, Failure.Unexpected(), message: message);
    
    public new static Result Fail(Failure failures, string? message = null)
        => new(false, failures, message);
}
