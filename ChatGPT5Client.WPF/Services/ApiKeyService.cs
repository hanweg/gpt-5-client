using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;

namespace ChatGPT5Client.WPF.Services;

public class ApiKeyService : IApiKeyService
{
    private readonly ILogger<ApiKeyService> _logger;
    private readonly string _apiKeyFilePath;
    private readonly byte[] _entropy;

    public ApiKeyService(ILogger<ApiKeyService> logger)
    {
        _logger = logger;
        
        var appDataPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ChatGPT5Client");
        
        Directory.CreateDirectory(appDataPath);
        _apiKeyFilePath = Path.Combine(appDataPath, "api.key");
        
        // Generate or load entropy for additional protection
        var entropyPath = Path.Combine(appDataPath, "entropy.dat");
        if (File.Exists(entropyPath))
        {
            _entropy = File.ReadAllBytes(entropyPath);
        }
        else
        {
            _entropy = new byte[20];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(_entropy);
            }
            File.WriteAllBytes(entropyPath, _entropy);
        }
    }

    public async Task<string?> GetApiKeyAsync()
    {
        try
        {
            if (!File.Exists(_apiKeyFilePath))
                return null;

            var encryptedData = await File.ReadAllBytesAsync(_apiKeyFilePath);
            
            // Use Windows Data Protection API for decryption
            var decryptedData = ProtectedData.Unprotect(encryptedData, _entropy, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(decryptedData);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve API key");
            return null;
        }
    }

    public async Task SaveApiKeyAsync(string apiKey)
    {
        try
        {
            var dataToEncrypt = Encoding.UTF8.GetBytes(apiKey);
            
            // Use Windows Data Protection API for encryption
            var encryptedData = ProtectedData.Protect(dataToEncrypt, _entropy, DataProtectionScope.CurrentUser);
            
            await File.WriteAllBytesAsync(_apiKeyFilePath, encryptedData);
            _logger.LogInformation("API key saved securely");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save API key");
            throw;
        }
    }

    public Task DeleteApiKeyAsync()
    {
        try
        {
            if (File.Exists(_apiKeyFilePath))
            {
                File.Delete(_apiKeyFilePath);
                _logger.LogInformation("API key deleted");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete API key");
        }
        
        return Task.CompletedTask;
    }

    public Task<bool> HasApiKeyAsync()
    {
        return Task.FromResult(File.Exists(_apiKeyFilePath));
    }
}