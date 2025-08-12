namespace ChatGPT5Client.WPF.Services;

public interface IApiKeyService
{
    Task<string?> GetApiKeyAsync();
    Task SaveApiKeyAsync(string apiKey);
    Task DeleteApiKeyAsync();
    Task<bool> HasApiKeyAsync();
}