namespace Kursora.Core.Exceptions;

public class NotFoundException : BaseException
{
    public NotFoundException(string entity, object id)
        : base($"{entity} with id '{id}' was not found.", 404)
    {
    }
}
