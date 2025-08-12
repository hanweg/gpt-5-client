using System;

namespace ChatGPT5Client.ApiClient.Exceptions;

public class OpenAIApiException : Exception
{
    public string? ErrorCode { get; set; }
    public int? StatusCode { get; set; }
    public string? RequestId { get; set; }

    public OpenAIApiException(string message) : base(message)
    {
    }

    public OpenAIApiException(string message, Exception innerException) : base(message, innerException)
    {
    }

    public OpenAIApiException(string message, string errorCode, int statusCode) : base(message)
    {
        ErrorCode = errorCode;
        StatusCode = statusCode;
    }
}