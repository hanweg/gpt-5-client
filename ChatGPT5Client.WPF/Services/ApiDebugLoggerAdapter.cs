using ChatGPT5Client.Core.Interfaces;
using ChatGPT5Client.WPF.ViewModels;

namespace ChatGPT5Client.WPF.Services;

public class ApiDebugLoggerAdapter : IApiDebugLogger
{
    private readonly DebugViewModel _debugViewModel;

    public ApiDebugLoggerAdapter(DebugViewModel debugViewModel)
    {
        _debugViewModel = debugViewModel;
    }

    public void LogRequest(string method, string url, string? headers, string? body)
    {
        _debugViewModel.LogRequest(method, url, headers, body);
    }

    public void LogResponse(string url, string? headers, string? body, int? statusCode = null)
    {
        _debugViewModel.LogResponse(url, headers, body, statusCode ?? 200);
    }

    public void LogStream(string url, string data)
    {
        _debugViewModel.LogStream(url, data);
    }
}