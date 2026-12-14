namespace EcoTrack.API.Models.Exceptions;

public abstract class DomainException : Exception
{
    public int StatusCode { get; }
    public string Title { get; }

    protected DomainException(int statusCode, string title, string message) : base(message)
    {
        StatusCode = statusCode;
        Title = title;
    }
}

public sealed class NotFoundException : DomainException
{
    public NotFoundException(string message)
        : base(StatusCodes.Status404NotFound, "Recurso não encontrado", message)
    {
    }
}

public sealed class ConflictException : DomainException
{
    public ConflictException(string message)
        : base(StatusCodes.Status409Conflict, "Conflito de regra de negócio", message)
    {
    }
}

public sealed class BusinessValidationException : DomainException
{
    public BusinessValidationException(string message)
        : base(StatusCodes.Status400BadRequest, "Dados de entrada inválidos", message)
    {
    }
}

public sealed class UnauthorizedDomainException : DomainException
{
    public UnauthorizedDomainException(string message)
        : base(StatusCodes.Status401Unauthorized, "Não autenticado", message)
    {
    }
}

public sealed class ForbiddenDomainException : DomainException
{
    public ForbiddenDomainException(string message)
        : base(StatusCodes.Status403Forbidden, "Acesso negado", message)
    {
    }
}
