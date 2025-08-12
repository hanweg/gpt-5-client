namespace ChatGPT5Client.Core.Interfaces;

public interface IApiDebugLogger
{
    void LogRequest(string method, string url, string? headers, string? body);
    void LogResponse(string url, string? headers, string? body, int? statusCode = null);
    void LogStream(string url, string data);
}