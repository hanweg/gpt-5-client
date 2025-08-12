using System;
using System.IO;
using System.Net.Http;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ChatGPT5Client.ApiClient.Services;
using ChatGPT5Client.Core.Interfaces;
using ChatGPT5Client.Data.Context;
using ChatGPT5Client.Data.Repositories;
using ChatGPT5Client.WPF.ViewModels;
using ChatGPT5Client.WPF.Services;
using ChatGPT5Client.WPF.Views;

namespace ChatGPT5Client.WPF;

public partial class App : Application
{
    private IHost? _host;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _host = Host.CreateDefaultBuilder()
            .ConfigureServices((context, services) =>
            {
                // Configure logging
                services.AddLogging(builder =>
                {
                    builder.AddConsole();
                    builder.AddDebug();
                });

                // Configure database
                var dbPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "ChatGPT5Client",
                    "chat.db");
                
                Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
                
                services.AddDbContext<ChatDbContext>(options =>
                    options.UseSqlite($"Data Source={dbPath}"));

                // Register repositories
                services.AddScoped<IConversationRepository, ConversationRepository>();
                services.AddScoped<IPromptTemplateRepository, PromptTemplateRepository>();

                // Register API services
                services.AddHttpClient<OpenAIService>();
                services.AddScoped<IOpenAIService>(provider => 
                {
                    var httpClient = provider.GetRequiredService<HttpClient>();
                    var logger = provider.GetRequiredService<ILogger<OpenAIService>>();
                    var debugLogger = provider.GetRequiredService<IApiDebugLogger>();
                    return new OpenAIService(httpClient, logger, debugLogger);
                });

                // Register application services
                services.AddSingleton<IApiKeyService, ApiKeyService>();
                services.AddSingleton<IApiDebugLogger, ApiDebugLoggerAdapter>();

                // Register ViewModels
                services.AddTransient<MainWindowViewModel>();
                services.AddSingleton<DebugViewModel>();

                // Register MainWindow
                services.AddSingleton<MainWindow>();
            })
            .Build();

        await _host.StartAsync();

        // Ensure database is created and migrations are applied
        using (var scope = _host.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<ChatDbContext>();
            await dbContext.Database.EnsureCreatedAsync();
        }

        var mainWindow = _host.Services.GetRequiredService<MainWindow>();
        mainWindow.DataContext = _host.Services.GetRequiredService<MainWindowViewModel>();
        mainWindow.Show();
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (_host != null)
        {
            await _host.StopAsync();
            _host.Dispose();
        }
        
        base.OnExit(e);
    }
}