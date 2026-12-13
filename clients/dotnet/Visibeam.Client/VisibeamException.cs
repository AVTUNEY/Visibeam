using System.Net;

namespace Visibeam.Client;

public sealed class VisibeamException : Exception
{
    public VisibeamException()
    {
    }

    public VisibeamException(string message)
        : base(message)
    {
    }

    public VisibeamException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public VisibeamException(HttpStatusCode status, string message, string? code = null)
        : base(message)
    {
        Status = status;
        Code = code;
    }

    public HttpStatusCode? Status { get; }

    public string? Code { get; }
}
