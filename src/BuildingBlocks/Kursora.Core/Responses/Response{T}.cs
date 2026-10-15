using System.Text.Json.Serialization;

namespace Kursora.Core.Responses;

public class Response<T> : IServiceResponse
{
    public ResponseCode ResponseCode { get; }
    public string Message { get; }
    public T? Data { get; }

    public Response(ResponseCode responseCode)
    {
        ResponseCode = responseCode;
        Message = responseCode.ToString();
    }

    public Response(ResponseCode responseCode, string message)
    {
        ResponseCode = responseCode;
        Message = message;
    }

    public Response(ResponseCode responseCode, T data)
    {
        ResponseCode = responseCode;
        Data = data;
        Message = responseCode.ToString();
    }

    [JsonConstructor]
    public Response(ResponseCode responseCode, T data, string message)
    {
        ResponseCode = responseCode;
        Data = data;
        Message = message;
    }
}
