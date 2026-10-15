namespace Kursora.Core.Exceptions;

public class ForbiddenException : BaseException
{
    public ForbiddenException(string message = "Access denied.") : base(message, 403)
    {
    }
}
