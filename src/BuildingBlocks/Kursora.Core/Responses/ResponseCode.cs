namespace Kursora.Core.Responses;

public enum ResponseCode
{
    Success = 200,
    Created = 201,
    NoContent = 204,
    BadRequest = 400,
    Unauthorized = 401,
    Forbidden = 403,
    NotFound = 404,
    Conflict = 409,
    UnprocessableEntity = 422,
    TooManyRequests = 429,
    Fail = 500,
    ServiceUnavailable = 503
}
