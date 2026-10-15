namespace Kursora.Core.Exceptions;

public class ValidationException : BaseException
{
    public List<string> Errors { get; }

    public ValidationException(List<string> errors) : base("Validation failed.", 400)
    {
        Errors = errors;
    }
}
