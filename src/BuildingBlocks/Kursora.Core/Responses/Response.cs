using System.Text.Json.Serialization;

namespace Kursora.Core.Responses;

public class Response : IServiceResponse
{
    public ResponseCode ResponseCode { get; }
    public string Message { get; }

    public Response(ResponseCode responseCode)
    {
        ResponseCode = responseCode;
        Message = responseCode.ToString();
    }

    [JsonConstructor]
    public Response(ResponseCode responseCode, string message)
    {
        ResponseCode = responseCode;
        Message = message;
    }
}
