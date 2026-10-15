namespace Kursora.Core.Exceptions;

public class BusinessRuleException : BaseException
{
    public BusinessRuleException(string message) : base(message, 422)
    {
    }
}
