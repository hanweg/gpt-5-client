using System;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ChatGPT5Client.WPF.ViewModels;

public partial class DebugViewModel : ObservableObject
{
    [ObservableProperty]
    private ObservableCollection<ApiLogEntry> _logEntries = new();

    [ObservableProperty]
    private bool _autoScroll = true;

    [ObservableProperty]
    private string _statusText = "Ready";

    private static DebugViewModel? _instance;
    public static DebugViewModel Instance => _instance ??= new DebugViewModel();

    public DebugViewModel()
    {
        _instance = this;
    }

    [RelayCommand]
    private void Clear()
    {
        LogEntries.Clear();
        StatusText = "Log cleared";
    }

    public void LogRequest(string method, string url, string? headers, string? body)
    {
        App.Current.Dispatcher.Invoke(() =>
        {
            LogEntries.Add(new ApiLogEntry
            {
                Type = "Request",
                Method = method,
                Url = url,
                Headers = headers,
                Body = body,
                Timestamp = DateTime.Now
            });
            StatusText = $"Request logged: {method} {url}";
        });
    }

    public void LogResponse(string url, string? headers, string? body, int? statusCode = null)
    {
        App.Current.Dispatcher.Invoke(() =>
        {
            LogEntries.Add(new ApiLogEntry
            {
                Type = "Response",
                Method = statusCode?.ToString() ?? "200",
                Url = url,
                Headers = headers,
                Body = body,
                Timestamp = DateTime.Now
            });
            StatusText = $"Response logged: {url}";
        });
    }

    public void LogStream(string url, string data)
    {
        App.Current.Dispatcher.Invoke(() =>
        {
            LogEntries.Add(new ApiLogEntry
            {
                Type = "Stream",
                Method = "SSE",
                Url = url,
                Body = data,
                Timestamp = DateTime.Now
            });
        });
    }
}

public class ApiLogEntry
{
    public string Type { get; set; } = string.Empty;
    public string Method { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string? Headers { get; set; }
    public string? Body { get; set; }
    public DateTime Timestamp { get; set; }
}