namespace Who.Application.Results;

public sealed record Failure(string Code, string Description = "")
{
    public static Failure None(string message = "") =>
        new("Failure.None", message);

    public static Failure Null(string message = "The specified result value is null.") =>
        new("Failure.NullValue", message);

    public static Failure NotFound(string message = "The specified resource was not found.") =>
        new("Failure.NotFound", message);

    public static Failure Unexpected(string message = "An unexpected error occurred.") =>
        new("Failure.Unexpected", message);

    public static Failure Conflict(string message = "The specified resource already exists.") =>
        new("Failure.Conflict", message);

    public static Failure Unauthorized(string message = "Unauthorized access.") =>
        new("Failure.Unauthorized", message);

    public static Failure Forbidden(string message = "You do not have permission to access this resource.") =>
        new("Failure.Forbidden", message);

    public static Failure Validation(string message = "One or more validation errors occurred.") =>
        new("Failure.Validation", message);

    public static Failure BadRequest(string message = "The request is invalid.") =>
        new("Failure.BadRequest", message);
}

