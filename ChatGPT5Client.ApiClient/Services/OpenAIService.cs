using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using ChatGPT5Client.ApiClient.Models;
using ChatGPT5Client.ApiClient.Streaming;
using ChatGPT5Client.Core.Models;
using ChatGPT5Client.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace ChatGPT5Client.ApiClient.Services;

public class OpenAIService : IOpenAIService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<OpenAIService> _logger;
    private readonly IApiDebugLogger? _debugLogger;
    private readonly JsonSerializerOptions _jsonOptions;
    private string? _apiKey;
    private string? _organization;
    private string? _project;

    private const string BaseUrl = "https://api.openai.com/v1";

    public OpenAIService(HttpClient httpClient, ILogger<OpenAIService> logger, IApiDebugLogger? debugLogger = null)
    {
        _httpClient = httpClient;
        _logger = logger;
        _debugLogger = debugLogger;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };
    }

    public void SetApiKey(string apiKey)
    {
        _apiKey = apiKey;
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
    }

    public void SetOrganization(string? organization)
    {
        _organization = organization;
        if (!string.IsNullOrEmpty(organization))
        {
            _httpClient.DefaultRequestHeaders.Remove("OpenAI-Organization");
            _httpClient.DefaultRequestHeaders.Add("OpenAI-Organization", organization);
        }
    }

    public void SetProject(string? project)
    {
        _project = project;
        if (!string.IsNullOrEmpty(project))
        {
            _httpClient.DefaultRequestHeaders.Remove("OpenAI-Project");
            _httpClient.DefaultRequestHeaders.Add("OpenAI-Project", project);
        }
    }

    public async Task<List<string>> GetAvailableModelsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            LogRequest("GET", $"{BaseUrl}/models", null, null);
            
            var response = await _httpClient.GetAsync($"{BaseUrl}/models", cancellationToken);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            LogResponse($"{BaseUrl}/models", null, json, (int)response.StatusCode);
            
            using var document = JsonDocument.Parse(json);
            
            var models = new List<string>();
            if (document.RootElement.TryGetProperty("data", out var data))
            {
                foreach (var model in data.EnumerateArray())
                {
                    if (model.TryGetProperty("id", out var id))
                    {
                        var modelId = id.GetString();
                        if (!string.IsNullOrEmpty(modelId) && modelId.Contains("gpt"))
                        {
                            models.Add(modelId);
                        }
                    }
                }
            }

            return models.OrderByDescending(m => m).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching available models");
            return new List<string> { "gpt-5", "gpt-5-mini" };
        }
    }

    public async Task<ResponseObject> CreateResponseAsync(ResponseRequest request, CancellationToken cancellationToken = default)
    {
        request.Stream = false;
        var json = JsonSerializer.Serialize(request, _jsonOptions);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        LogRequest("POST", $"{BaseUrl}/responses", GetHeaders(), json);
        
        var response = await _httpClient.PostAsync($"{BaseUrl}/responses", content, cancellationToken);
        response.EnsureSuccessStatusCode();

        var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
        LogResponse($"{BaseUrl}/responses", null, responseJson, (int)response.StatusCode);
        
        var responseObject = JsonSerializer.Deserialize<ResponseObject>(responseJson, _jsonOptions);
        
        return responseObject ?? throw new InvalidOperationException("Failed to deserialize response");
    }

    public async IAsyncEnumerable<StreamEvent> CreateResponseStreamAsync(
        ResponseRequest request, 
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        request.Stream = true;
        var json = JsonSerializer.Serialize(request, _jsonOptions);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        LogRequest("POST", $"{BaseUrl}/responses (streaming)", GetHeaders(), json);
        
        var requestMessage = new HttpRequestMessage(HttpMethod.Post, $"{BaseUrl}/responses")
        {
            Content = content
        };

        using var response = await _httpClient.SendAsync(requestMessage, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        
        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
            LogResponse($"{BaseUrl}/responses (streaming)", null, $"Error {(int)response.StatusCode}: {errorBody}", (int)response.StatusCode);
            _logger.LogError("API Error {StatusCode}: {ErrorBody}", response.StatusCode, errorBody);
        }
        
        response.EnsureSuccessStatusCode();
        
        LogResponse($"{BaseUrl}/responses (streaming)", null, "[Stream Started]", (int)response.StatusCode);

        using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(stream);

        var parser = new SseParser();
        var eventQueue = new Queue<StreamEvent>();

        parser.EventReceived += (sender, e) => 
        {
            eventQueue.Enqueue(e);
            var eventType = e.GetType().Name;
            var eventData = e switch
            {
                ContentBlockDeltaEvent delta => $"Delta: {delta.Data.Delta}",
                ResponseDoneEvent done => $"Done - Usage: {done.Data.Usage?.TotalTokens} tokens",
                _ => JsonSerializer.Serialize(e, _jsonOptions)
            };
            LogStream($"{BaseUrl}/responses", $"[{eventType}] {eventData}");
        };
        parser.ErrorReceived += (sender, error) => _logger.LogError("SSE parsing error: {Error}", error);

        var buffer = new char[1024];
        while (!cancellationToken.IsCancellationRequested)
        {
            var bytesRead = await reader.ReadAsync(buffer, cancellationToken);
            if (bytesRead == 0) break;

            var chunk = new string(buffer, 0, bytesRead);
            parser.ProcessChunk(chunk);

            while (eventQueue.Count > 0)
            {
                yield return eventQueue.Dequeue();
            }
        }
        
        LogStream($"{BaseUrl}/responses", "[Stream Ended]");
    }
    
    private void LogRequest(string method, string url, string? headers, string? body)
    {
        _debugLogger?.LogRequest(method, url, headers, body);
    }
    
    private void LogResponse(string url, string? headers, string? body, int statusCode)
    {
        _debugLogger?.LogResponse(url, headers, body, statusCode);
    }
    
    private void LogStream(string url, string data)
    {
        _debugLogger?.LogStream(url, data);
    }
    
    private string GetHeaders()
    {
        var headers = new StringBuilder();
        foreach (var header in _httpClient.DefaultRequestHeaders)
        {
            headers.AppendLine($"{header.Key}: {string.Join(", ", header.Value)}");
        }
        return headers.ToString();
    }
}