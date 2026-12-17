namespace SentinelaRj.Domain.Common;

public enum DomainErrorType
{
    Validation,
    NotFound,
    Conflict,
    ServiceUnavailable
}

public sealed record DomainError(string Code, string Message, DomainErrorType Type)
{
    public static DomainError Validation(string code, string message) =>
        new(code, message, DomainErrorType.Validation);

    public static DomainError NotFound(string code, string message) =>
        new(code, message, DomainErrorType.NotFound);

    public static DomainError Conflict(string code, string message) =>
        new(code, message, DomainErrorType.Conflict);

    public static DomainError ServiceUnavailable(string code, string message) =>
        new(code, message, DomainErrorType.ServiceUnavailable);
}
