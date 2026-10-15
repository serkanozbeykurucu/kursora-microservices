namespace Kursora.Core.Responses;

public interface IServiceResponse
{
    ResponseCode ResponseCode { get; }
    string Message { get; }
}
