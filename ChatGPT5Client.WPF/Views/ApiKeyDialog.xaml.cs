using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Navigation;
using ChatGPT5Client.ApiClient.Services;
using ChatGPT5Client.WPF.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ChatGPT5Client.WPF.Views;

public partial class ApiKeyDialog : Window
{
    private readonly IApiKeyService _apiKeyService;
    private readonly IOpenAIService _openAIService;
    
    public string? ApiKey { get; private set; }
    public string? Organization { get; private set; }
    public string? Project { get; private set; }

    public ApiKeyDialog(IApiKeyService apiKeyService, IOpenAIService openAIService)
    {
        InitializeComponent();
        _apiKeyService = apiKeyService;
        _openAIService = openAIService;
        
        LoadExistingKey();
    }

    private async void LoadExistingKey()
    {
        var existingKey = await _apiKeyService.GetApiKeyAsync();
        if (!string.IsNullOrEmpty(existingKey))
        {
            ApiKeyBox.Password = existingKey;
        }
    }

    private void Hyperlink_RequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = e.Uri.AbsoluteUri,
            UseShellExecute = true
        });
        e.Handled = true;
    }

    private async void TestButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(ApiKeyBox.Password))
        {
            MessageBox.Show("Please enter an API key.", "Validation Error", 
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        TestButton.IsEnabled = false;
        TestButton.Content = "Testing...";

        try
        {
            _openAIService.SetApiKey(ApiKeyBox.Password);
            _openAIService.SetOrganization(OrganizationBox.Text);
            _openAIService.SetProject(ProjectBox.Text);

            var models = await _openAIService.GetAvailableModelsAsync();
            
            MessageBox.Show($"Connection successful! Found {models.Count} available models.", 
                "Success", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Connection failed: {ex.Message}", 
                "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            TestButton.IsEnabled = true;
            TestButton.Content = "Test Connection";
        }
    }

    private async void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(ApiKeyBox.Password))
        {
            MessageBox.Show("Please enter an API key.", "Validation Error", 
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            await _apiKeyService.SaveApiKeyAsync(ApiKeyBox.Password);
            ApiKey = ApiKeyBox.Password;
            Organization = OrganizationBox.Text;
            Project = ProjectBox.Text;
            
            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to save API key: {ex.Message}", 
                "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}