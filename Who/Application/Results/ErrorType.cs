namespace Who.Application.Results;

public enum ErrorType {
    BadRequest,
    NotFound,
    ValidationFailure,
    Unauthorized,
    Unauthenticated,
    Unknown,
    Unexpected,
}