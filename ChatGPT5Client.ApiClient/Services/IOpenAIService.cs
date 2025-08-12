using System;
using ChatGPT5Client.ApiClient.Models;
using ChatGPT5Client.Core.Models;

namespace ChatGPT5Client.ApiClient.Services;

public interface IOpenAIService
{
    Task<List<string>> GetAvailableModelsAsync(CancellationToken cancellationToken = default);
    Task<ResponseObject> CreateResponseAsync(ResponseRequest request, CancellationToken cancellationToken = default);
    IAsyncEnumerable<StreamEvent> CreateResponseStreamAsync(ResponseRequest request, CancellationToken cancellationToken = default);
    void SetApiKey(string apiKey);
    void SetOrganization(string? organization);
    void SetProject(string? project);
}