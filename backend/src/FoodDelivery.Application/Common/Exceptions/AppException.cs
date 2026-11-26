namespace FoodDelivery.Application.Common.Exceptions;

public abstract class AppException : Exception
{
    protected AppException(string message, int statusCode) : base(message)
    {
        StatusCode = statusCode;
    }

    public int StatusCode { get; }
    public abstract string Title { get; }
}

public sealed class NotFoundException : AppException
{
    public NotFoundException(string message) : base(message, 404) { }
    public override string Title => "Not Found";
}

public sealed class ConflictException : AppException
{
    public ConflictException(string message) : base(message, 409) { }
    public override string Title => "Conflict";
}

public sealed class UnauthorizedException : AppException
{
    public UnauthorizedException(string message) : base(message, 401) { }
    public override string Title => "Unauthorized";
}

public sealed class ForbiddenException : AppException
{
    public ForbiddenException(string message) : base(message, 403) { }
    public override string Title => "Forbidden";
}

public sealed class BadRequestException : AppException
{
    public BadRequestException(string message) : base(message, 400) { }
    public override string Title => "Bad Request";
}
