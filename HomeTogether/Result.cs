namespace HomeTogether;

public readonly record struct Result<T>(T? Value, string? Error) where T : class
{
    public bool IsSuccess => Error is null && Value is not null;

    public static Result<T> Ok(T value) => new(value, null);

    public static Result<T> Fail(string error) => new(null, error);
}
