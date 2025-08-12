using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ChatGPT5Client.Core.Models;
using ChatGPT5Client.ApiClient.Services;
using ChatGPT5Client.Data.Repositories;
using ChatGPT5Client.WPF.Services;
using ChatGPT5Client.WPF.Views;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;

namespace ChatGPT5Client.WPF.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    private readonly IOpenAIService _openAIService;
    private readonly IConversationRepository _conversationRepository;
    private readonly IApiKeyService _apiKeyService;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<MainWindowViewModel> _logger;
    private readonly ILoggerFactory _loggerFactory;
    private DebugWindow? _debugWindow;

    private ConversationViewModel? _currentConversation;
    
    public ConversationViewModel? CurrentConversation
    {
        get => _currentConversation;
        set
        {
            if (_currentConversation != value)
            {
                _logger.LogInformation($"Setting CurrentConversation. Old: {_currentConversation?.Conversation.Title ?? "null"}, New: {value?.Conversation.Title ?? "null"}");
                Console.WriteLine($"Setting CurrentConversation. Old: {_currentConversation?.Conversation.Title ?? "null"}, New: {value?.Conversation.Title ?? "null"}");
                
                var oldValue = _currentConversation;
                _currentConversation = value;
                OnPropertyChanged(nameof(CurrentConversation));
                
                if (value != null)
                {
                    Console.WriteLine($"New CurrentConversation has {value.Messages.Count} messages");
                    foreach (var msg in value.Messages.Take(3))
                    {
                        Console.WriteLine($"  - {msg.Role}: {msg.DisplayContent.Substring(0, Math.Min(50, msg.DisplayContent.Length))}...");
                    }
                }
            }
        }
    }

    [ObservableProperty]
    private ObservableCollection<ConversationListItemViewModel> _conversations = new();

    [ObservableProperty]
    private string _statusText = "Ready";

    [ObservableProperty]
    private int _totalTokens;

    [ObservableProperty]
    private int _currentTurnTokens;

    [ObservableProperty]
    private bool _isStreaming;

    [ObservableProperty]
    private string _selectedModel = "gpt-5";

    [ObservableProperty]
    private ObservableCollection<string> _availableModels = new();

    [ObservableProperty]
    private bool _isSidebarVisible = true;

    private int _selectedTabIndex = 0;
    
    public int SelectedTabIndex 
    { 
        get => _selectedTabIndex;
        set
        {
            if (SetProperty(ref _selectedTabIndex, value))
            {
                OnSelectedTabIndexChanged(value);
            }
        }
    }
    
    private async void OnSelectedTabIndexChanged(int newIndex)
    {
        // If switching to Loom tab (index 1), load the graph
        if (newIndex == 1 && CurrentConversation != null && LoomViewModel != null)
        {
            await LoomViewModel.LoadConversationGraph(CurrentConversation.Id);
        }
    }

    [ObservableProperty]
    private ObservableCollection<ConversationListItemViewModel> _conversationsToMerge = new();

    [ObservableProperty]
    private bool _isMergeMode = false;

    [ObservableProperty]
    private LoomVisualizationViewModel? _loomViewModel;

    public MainWindowViewModel(
        IOpenAIService openAIService,
        IConversationRepository conversationRepository,
        IApiKeyService apiKeyService,
        IServiceProvider serviceProvider,
        ILogger<MainWindowViewModel> logger,
        ILoggerFactory loggerFactory)
    {
        _openAIService = openAIService;
        _conversationRepository = conversationRepository;
        _apiKeyService = apiKeyService;
        _serviceProvider = serviceProvider;
        _logger = logger;
        _loggerFactory = loggerFactory;
        
        // Initialize Loom view model
        var loomLogger = loggerFactory.CreateLogger<LoomVisualizationViewModel>();
        LoomViewModel = new LoomVisualizationViewModel(conversationRepository, loomLogger, this);
        
        InitializeAsync();
    }

    private async void InitializeAsync()
    {
        try
        {
            Console.WriteLine("InitializeAsync started");
            
            // Load API key if available
            var apiKey = await _apiKeyService.GetApiKeyAsync();
            if (!string.IsNullOrEmpty(apiKey))
            {
                _openAIService.SetApiKey(apiKey);
                await LoadAvailableModelsAsync();
            }
            else
            {
                // Defer showing API key dialog until window is loaded
                StatusText = "No API key configured. Please go to Settings → API Key Configuration";
            }
            
            await LoadConversationsAsync();
            Console.WriteLine($"Conversations loaded: {Conversations.Count}");
            
            // Create a default conversation if none exists, or load the first one
            if (CurrentConversation == null)
            {
                if (Conversations.Count == 0)
                {
                    Console.WriteLine("Creating new conversation...");
                    await NewConversation();
                    Console.WriteLine($"CurrentConversation is null after NewConversation: {CurrentConversation == null}");
                }
                else
                {
                    Console.WriteLine($"Loading first conversation from {Conversations.Count} existing conversations");
                    await LoadConversation(Conversations.First());
                    Console.WriteLine($"CurrentConversation is null after LoadConversation: {CurrentConversation == null}");
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in InitializeAsync: {ex.Message}");
            Console.WriteLine(ex.StackTrace);
            _logger.LogError(ex, "Error in InitializeAsync");
        }
    }

    private bool _isCreatingNewConversation = false;
    
    [RelayCommand]
    private async Task NewConversation()
    {
        if (_isCreatingNewConversation)
        {
            Console.WriteLine("NewConversation: Already creating a conversation, skipping");
            return;
        }
        
        _isCreatingNewConversation = true;
        
        try
        {
            Console.WriteLine("NewConversation called");
            
            // Save current conversation before creating new one
            await SaveCurrentConversationAsync();
            
            var conversation = new Conversation
            {
                Id = Guid.NewGuid(), // Ensure we have a new ID
                Title = "New Chat",
                Model = SelectedModel,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            Console.WriteLine($"Created conversation object with ID: {conversation.Id}, model: {SelectedModel}");

            var conversationLogger = _loggerFactory.CreateLogger<ConversationViewModel>();
            CurrentConversation = new ConversationViewModel(conversation, _openAIService, conversationLogger);
            Console.WriteLine($"Created ConversationViewModel. CurrentConversation is null: {CurrentConversation == null}");
            
            // Subscribe to token updates and conversation changes
            if (CurrentConversation != null)
            {
                CurrentConversation.TokensStreamed += (s, tokens) => 
                {
                    CurrentTurnTokens = tokens;
                };
                CurrentConversation.PropertyChanged += async (s, e) =>
                {
                    if (e.PropertyName == nameof(ConversationViewModel.StreamingTokenCount))
                    {
                        UpdateTokenCounts();
                    }
                };
                
                // If we're on the Loom tab, load the graph for this conversation
                if (SelectedTabIndex == 1 && LoomViewModel != null)
                {
                    await LoomViewModel.LoadConversationGraph(CurrentConversation.Id);
                }
                CurrentConversation.MessageAdded += async (s, e) =>
                {
                    Console.WriteLine("MessageAdded event received - saving conversation immediately");
                    // Save immediately, not in background
                    await SaveCurrentConversationAsync();
                };
            }
            
            // Save the new conversation
            var entity = MapModelToEntity(CurrentConversation.Conversation);
            await _conversationRepository.CreateAsync(entity);
            Console.WriteLine($"Created new conversation in database with ID: {entity.Id}");
            
            // Reload conversations to show new one in sidebar
            await LoadConversationsAsync();
            
            // Ensure the new conversation is selected
            var newItem = Conversations.FirstOrDefault(c => c.Id == entity.Id);
            if (newItem != null)
            {
                Console.WriteLine($"Found new conversation in sidebar: {newItem.Title}");
            }
            else
            {
                Console.WriteLine("WARNING: New conversation not found in sidebar after reload");
            }
            
            Console.WriteLine("NewConversation completed");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in NewConversation: {ex.Message}");
            Console.WriteLine(ex.StackTrace);
            _logger.LogError(ex, "Error creating new conversation");
        }
        finally
        {
            _isCreatingNewConversation = false;
        }
    }

    [RelayCommand]
    private async Task LoadConversation(ConversationListItemViewModel item)
    {
        try
        {
            _logger.LogInformation($"LoadConversation called for: {item.Title} (ID: {item.Id})");
            Console.WriteLine($"LoadConversation called for: {item.Title} (ID: {item.Id})");
            
            // Don't reload if it's already the current conversation
            if (CurrentConversation?.Id == item.Id)
            {
                _logger.LogInformation("Conversation already loaded, skipping");
                return;
            }
            
            // Save the current conversation before switching
            await SaveCurrentConversationAsync();
            
            var entity = await _conversationRepository.GetByIdAsync(item.Id, true);
            if (entity != null)
            {
                _logger.LogInformation($"Found conversation entity with {entity.Messages.Count} messages");
                Console.WriteLine($"Found conversation entity with {entity.Messages.Count} messages");
                
                var conversation = MapEntityToModel(entity);
                _logger.LogInformation($"Mapped to model with {conversation.Messages.Count} messages");
                Console.WriteLine($"Mapped to model with {conversation.Messages.Count} messages");
                
                var conversationLogger = _loggerFactory.CreateLogger<ConversationViewModel>();
                CurrentConversation = new ConversationViewModel(conversation, _openAIService, conversationLogger);
                
                _logger.LogInformation($"Created ConversationViewModel with {CurrentConversation.Messages.Count} messages");
                Console.WriteLine($"Created ConversationViewModel with {CurrentConversation.Messages.Count} messages");
                
                // Subscribe to token updates and conversation changes
                if (CurrentConversation != null)
                {
                    CurrentConversation.TokensStreamed += (s, tokens) => 
                    {
                        CurrentTurnTokens = tokens;
                    };
                    CurrentConversation.PropertyChanged += (s, e) =>
                    {
                        if (e.PropertyName == nameof(ConversationViewModel.StreamingTokenCount))
                        {
                            UpdateTokenCounts();
                        }
                    };
                    CurrentConversation.MessageAdded += async (s, e) =>
                    {
                        Console.WriteLine("MessageAdded event received - saving conversation immediately");
                        // Save immediately, not in background
                        await SaveCurrentConversationAsync();
                    };
                }
                
                UpdateTokenCounts();
                StatusText = $"Loaded conversation: {conversation.Title}";
            }
            else
            {
                _logger.LogWarning($"Conversation entity not found for ID: {item.Id}");
                Console.WriteLine($"WARNING: Conversation entity not found for ID: {item.Id}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading conversation");
            StatusText = "Failed to load conversation";
        }
    }

    [RelayCommand]
    private async Task DeleteConversation(ConversationListItemViewModel item)
    {
        _logger.LogInformation($"DeleteConversation called with: {item?.Title ?? "null"}");
        Console.WriteLine($"DeleteConversation called with: {item?.Title ?? "null"} (ID: {item?.Id})");
        
        try
        {
            // If this is the current conversation, clear it first
            if (CurrentConversation?.Id == item.Id)
            {
                CurrentConversation = null;
            }
            
            await _conversationRepository.DeleteAsync(item.Id);
            Console.WriteLine($"Successfully deleted conversation from database");
            
            Conversations.Remove(item);
            StatusText = "Conversation deleted";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting conversation");
            StatusText = "Failed to delete conversation";
            Console.WriteLine($"Error deleting conversation: {ex.Message}");
            Console.WriteLine($"Stack trace: {ex.StackTrace}");
        }
    }

    [RelayCommand]
    private async Task RenameConversation(ConversationListItemViewModel? conversation)
    {
        _logger.LogInformation($"RenameConversation called with: {conversation?.Title ?? "null"}");
        Console.WriteLine($"RenameConversation called with: {conversation?.Title ?? "null"}");
        
        if (conversation == null) 
        {
            Console.WriteLine("RenameConversation: conversation is null, returning");
            return;
        }

        // Create a simple input dialog
        var inputDialog = new System.Windows.Window
        {
            Title = "Rename Conversation",
            Width = 400,
            Height = 150,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = Application.Current.MainWindow
        };

        var stackPanel = new System.Windows.Controls.StackPanel { Margin = new Thickness(10) };
        var textBlock = new System.Windows.Controls.TextBlock { Text = "Enter new name:", Margin = new Thickness(0, 0, 0, 10) };
        var textBox = new System.Windows.Controls.TextBox { Text = conversation.Title, Margin = new Thickness(0, 0, 0, 10) };
        
        var buttonPanel = new System.Windows.Controls.StackPanel 
        { 
            Orientation = System.Windows.Controls.Orientation.Horizontal, 
            HorizontalAlignment = System.Windows.HorizontalAlignment.Right 
        };
        
        var okButton = new System.Windows.Controls.Button 
        { 
            Content = "OK", 
            Width = 75, 
            Margin = new Thickness(0, 0, 10, 0),
            IsDefault = true
        };
        
        var cancelButton = new System.Windows.Controls.Button 
        { 
            Content = "Cancel", 
            Width = 75,
            IsCancel = true
        };

        okButton.Click += (s, e) => { inputDialog.DialogResult = true; };
        cancelButton.Click += (s, e) => { inputDialog.DialogResult = false; };

        buttonPanel.Children.Add(okButton);
        buttonPanel.Children.Add(cancelButton);
        
        stackPanel.Children.Add(textBlock);
        stackPanel.Children.Add(textBox);
        stackPanel.Children.Add(buttonPanel);
        
        inputDialog.Content = stackPanel;
        textBox.SelectAll();
        textBox.Focus();

        if (inputDialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(textBox.Text))
        {
            try
            {
                Console.WriteLine($"Renaming conversation {conversation.Id} to '{textBox.Text}'");
                
                // Update the conversation title - don't load with messages to avoid tracking issues
                var conversationEntity = await _conversationRepository.GetByIdAsync(conversation.Id, false);
                if (conversationEntity != null)
                {
                    conversationEntity.Title = textBox.Text;
                    conversationEntity.UpdatedAt = DateTime.UtcNow;
                    await _conversationRepository.UpdateAsync(conversationEntity);
                    
                    // Update the view model
                    conversation.Title = textBox.Text;
                    conversation.UpdatedAt = conversationEntity.UpdatedAt;
                    
                    // If this is the current conversation, update its title too
                    if (CurrentConversation?.Id == conversation.Id)
                    {
                        CurrentConversation.Conversation.Title = textBox.Text;
                    }
                    
                    StatusText = "Conversation renamed successfully";
                    Console.WriteLine($"Successfully renamed conversation to '{textBox.Text}'");
                }
                else
                {
                    Console.WriteLine($"Could not find conversation entity with ID {conversation.Id}");
                    StatusText = "Conversation not found";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error renaming conversation");
                StatusText = "Failed to rename conversation";
                Console.WriteLine($"Error renaming conversation: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
            }
        }
    }

    [RelayCommand]
    private async Task ForkConversation(ConversationListItemViewModel? conversation = null)
    {
        // Use the provided conversation or fall back to current conversation
        var conversationToFork = conversation?.Id ?? CurrentConversation?.Id;
        
        if (conversationToFork == null)
        {
            StatusText = "No conversation selected to fork";
            return;
        }

        try
        {
            var forkedEntity = await _conversationRepository.ForkAsync(conversationToFork.Value);
            var forkedConversation = MapEntityToModel(forkedEntity);
            
            var conversationLogger = _loggerFactory.CreateLogger<ConversationViewModel>();
            CurrentConversation = new ConversationViewModel(forkedConversation, _openAIService, conversationLogger);
            
            // Subscribe to events
            if (CurrentConversation != null)
            {
                CurrentConversation.TokensStreamed += (s, tokens) => 
                {
                    CurrentTurnTokens = tokens;
                };
                CurrentConversation.PropertyChanged += async (s, e) =>
                {
                    if (e.PropertyName == nameof(ConversationViewModel.StreamingTokenCount))
                    {
                        UpdateTokenCounts();
                    }
                };
                
                // If we're on the Loom tab, load the graph for this conversation
                if (SelectedTabIndex == 1 && LoomViewModel != null)
                {
                    await LoomViewModel.LoadConversationGraph(CurrentConversation.Id);
                }
                CurrentConversation.MessageAdded += async (s, e) =>
                {
                    Console.WriteLine("MessageAdded event received - saving conversation immediately");
                    await SaveCurrentConversationAsync();
                };
            }
            
            await LoadConversationsAsync();
            StatusText = "Conversation forked successfully";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error forking conversation");
            StatusText = "Failed to fork conversation";
        }
    }

    [RelayCommand]
    private void StartMergeMode(ConversationListItemViewModel? conversation)
    {
        if (conversation == null) return;
        
        IsMergeMode = true;
        ConversationsToMerge.Clear();
        ConversationsToMerge.Add(conversation);
        conversation.IsSelectedForMerge = true;
        StatusText = $"Merge mode: Selected '{conversation.Title}'. Click other conversations to merge, then confirm.";
    }

    [RelayCommand]
    private void AddToMerge(ConversationListItemViewModel? conversation)
    {
        if (conversation == null || !IsMergeMode) return;
        
        if (ConversationsToMerge.Contains(conversation))
        {
            ConversationsToMerge.Remove(conversation);
            conversation.IsSelectedForMerge = false;
            StatusText = $"Removed '{conversation.Title}' from merge selection.";
        }
        else
        {
            ConversationsToMerge.Add(conversation);
            conversation.IsSelectedForMerge = true;
            StatusText = $"Added '{conversation.Title}' to merge selection. Total: {ConversationsToMerge.Count} conversations.";
        }
    }

    [RelayCommand]
    private void CancelMergeMode()
    {
        // Clear all merge selections
        foreach (var conv in ConversationsToMerge)
        {
            conv.IsSelectedForMerge = false;
        }
        
        IsMergeMode = false;
        ConversationsToMerge.Clear();
        StatusText = "Merge mode cancelled.";
    }

    [RelayCommand]
    private async Task ConfirmMerge()
    {
        if (ConversationsToMerge.Count < 2)
        {
            MessageBox.Show("Please select at least 2 conversations to merge.", "Merge Conversations", 
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        // Create merge strategy selection dialog
        var dialog = new Window
        {
            Title = "Merge Conversations",
            Width = 500,
            Height = 350,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = Application.Current.MainWindow
        };

        var stackPanel = new System.Windows.Controls.StackPanel { Margin = new Thickness(20) };
        
        var headerText = new System.Windows.Controls.TextBlock 
        { 
            Text = $"Merging {ConversationsToMerge.Count} conversations:",
            FontWeight = System.Windows.FontWeights.Bold,
            Margin = new Thickness(0, 0, 0, 10)
        };
        stackPanel.Children.Add(headerText);

        // List conversations to merge
        foreach (var conv in ConversationsToMerge)
        {
            var convText = new System.Windows.Controls.TextBlock 
            { 
                Text = $"• {conv.Title}",
                Margin = new Thickness(10, 2, 0, 2)
            };
            stackPanel.Children.Add(convText);
        }

        var strategyLabel = new System.Windows.Controls.TextBlock 
        { 
            Text = "Select merge strategy:",
            Margin = new Thickness(0, 20, 0, 10)
        };
        stackPanel.Children.Add(strategyLabel);

        var strategyCombo = new System.Windows.Controls.ComboBox 
        { 
            Margin = new Thickness(0, 0, 0, 10),
            SelectedIndex = 0
        };
        strategyCombo.Items.Add("Chronological (by timestamp)");
        strategyCombo.Items.Add("Alternate (round-robin)");
        stackPanel.Children.Add(strategyCombo);

        var buttonPanel = new System.Windows.Controls.StackPanel 
        { 
            Orientation = System.Windows.Controls.Orientation.Horizontal, 
            HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
            Margin = new Thickness(0, 20, 0, 0)
        };
        
        var confirmButton = new System.Windows.Controls.Button 
        { 
            Content = "Merge", 
            Width = 100, 
            Height = 35,
            Margin = new Thickness(0, 0, 10, 0),
            IsDefault = true
        };
        
        var cancelButton = new System.Windows.Controls.Button 
        { 
            Content = "Cancel", 
            Width = 100,
            Height = 35,
            IsCancel = true
        };

        confirmButton.Click += (s, e) => { dialog.DialogResult = true; };
        cancelButton.Click += (s, e) => { dialog.DialogResult = false; };

        buttonPanel.Children.Add(confirmButton);
        buttonPanel.Children.Add(cancelButton);
        
        stackPanel.Children.Add(buttonPanel);
        dialog.Content = stackPanel;

        if (dialog.ShowDialog() == true)
        {
            try
            {
                var strategy = strategyCombo.SelectedIndex == 0 ? "chronological" : "alternate";
                var conversationIds = ConversationsToMerge.Select(c => c.Id).ToList();
                
                StatusText = "Merging conversations...";
                var mergedEntity = await _conversationRepository.MergeAsync(conversationIds, strategy);
                var mergedConversation = MapEntityToModel(mergedEntity);
                
                // Load the merged conversation
                var conversationLogger = _loggerFactory.CreateLogger<ConversationViewModel>();
                CurrentConversation = new ConversationViewModel(mergedConversation, _openAIService, conversationLogger);
                
                // Subscribe to events
                if (CurrentConversation != null)
                {
                    CurrentConversation.TokensStreamed += (s, tokens) => 
                    {
                        CurrentTurnTokens = tokens;
                    };
                    CurrentConversation.PropertyChanged += (s, e) =>
                    {
                        if (e.PropertyName == nameof(ConversationViewModel.StreamingTokenCount))
                        {
                            UpdateTokenCounts();
                        }
                    };
                    CurrentConversation.MessageAdded += async (s, e) =>
                    {
                        Console.WriteLine("MessageAdded event received - saving conversation immediately");
                        await SaveCurrentConversationAsync();
                    };
                }
                
                await LoadConversationsAsync();
                StatusText = "Conversations merged successfully";
                
                // Clear selections and exit merge mode
                foreach (var conv in ConversationsToMerge)
                {
                    conv.IsSelectedForMerge = false;
                }
                IsMergeMode = false;
                ConversationsToMerge.Clear();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error merging conversations");
                
                // Get the inner exception details
                var errorMessage = ex.Message;
                if (ex.InnerException != null)
                {
                    errorMessage += $"\n\nInner Exception: {ex.InnerException.Message}";
                    Console.WriteLine($"Merge error inner exception: {ex.InnerException}");
                }
                
                Console.WriteLine($"Full merge error: {ex}");
                
                MessageBox.Show($"Failed to merge conversations:\n{errorMessage}", "Merge Error", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
                StatusText = "Failed to merge conversations";
            }
        }
    }

    [RelayCommand]
    private void ToggleSidebar()
    {
        IsSidebarVisible = !IsSidebarVisible;
    }

    [RelayCommand]
    private void ShowChatTab()
    {
        SelectedTabIndex = 0;
    }

    [RelayCommand]
    private async Task ShowLoomTab()
    {
        SelectedTabIndex = 1;
        
        // Load the graph for the current conversation
        if (CurrentConversation != null && LoomViewModel != null)
        {
            await LoomViewModel.LoadConversationGraph(CurrentConversation.Id);
        }
    }

    [RelayCommand]
    private async Task ConfigureApiKey()
    {
        var dialog = new ApiKeyDialog(_apiKeyService, _openAIService)
        {
            Owner = Application.Current.MainWindow
        };

        if (dialog.ShowDialog() == true && !string.IsNullOrEmpty(dialog.ApiKey))
        {
            _openAIService.SetApiKey(dialog.ApiKey);
            _openAIService.SetOrganization(dialog.Organization);
            _openAIService.SetProject(dialog.Project);
            
            await LoadAvailableModelsAsync();
            StatusText = "API key configured successfully";
        }
    }

    [RelayCommand]
    private async Task RefreshModels()
    {
        StatusText = "Fetching available models...";
        await LoadAvailableModelsAsync();
        StatusText = $"Loaded {AvailableModels.Count} models";
    }

    [RelayCommand]
    private void SelectModel(string model)
    {
        SelectedModel = model;
        if (CurrentConversation != null)
        {
            CurrentConversation.Conversation.Model = model;
        }
        StatusText = $"Selected model: {model}";
    }

    [RelayCommand]
    private void ShowDebugWindow()
    {
        if (_debugWindow == null || !_debugWindow.IsLoaded)
        {
            _debugWindow = new DebugWindow(DebugViewModel.Instance)
            {
                Owner = Application.Current.MainWindow
            };
            _debugWindow.Show();
        }
        else
        {
            _debugWindow.Activate();
        }
    }

    [RelayCommand]
    private void Exit()
    {
        Application.Current.Shutdown();
    }

    [RelayCommand]
    private void OpenConversation()
    {
        // TODO: Implement open conversation dialog
        StatusText = "Open conversation dialog not yet implemented";
    }

    [RelayCommand]
    private async Task SaveConversation()
    {
        await SaveCurrentConversationAsync();
        StatusText = "Conversation saved";
    }

    [RelayCommand]
    private void ExportMarkdown()
    {
        // TODO: Implement export to markdown
        StatusText = "Export to markdown not yet implemented";
    }

    [RelayCommand]
    private void ExportText()
    {
        // TODO: Implement export to text
        StatusText = "Export to text not yet implemented";
    }

    [RelayCommand]
    private void ExportJson()
    {
        // TODO: Implement export to JSON
        StatusText = "Export to JSON not yet implemented";
    }

    [RelayCommand]
    private void DeleteMessage()
    {
        // TODO: Implement delete message
        StatusText = "Delete message not yet implemented";
    }

    [RelayCommand]
    private void ClearConversation()
    {
        if (CurrentConversation != null)
        {
            CurrentConversation.Messages.Clear();
            CurrentConversation.Conversation.Messages.Clear();
            StatusText = "Conversation cleared";
        }
    }

    [RelayCommand]
    private void ManageTemplates()
    {
        // TODO: Implement template management
        StatusText = "Template management not yet implemented";
    }

    [RelayCommand]
    private void ConversationSettings()
    {
        // TODO: Implement conversation settings dialog
        StatusText = "Conversation settings not yet implemented";
    }

    [RelayCommand]
    private void OpenDocumentation()
    {
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName = "https://platform.openai.com/docs/api-reference",
            UseShellExecute = true
        });
    }

    [RelayCommand]
    private void ShowAbout()
    {
        MessageBox.Show(
            "GPT-5 Chat Client\nVersion 1.0.0\n\nA Windows client for OpenAI's GPT-5 API",
            "About GPT-5 Chat Client",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    private async Task LoadConversationsAsync()
    {
        try
        {
            var entities = await _conversationRepository.GetRecentAsync(50);
            Conversations.Clear();
            
            foreach (var entity in entities)
            {
                Conversations.Add(new ConversationListItemViewModel
                {
                    Id = entity.Id,
                    Title = entity.Title,
                    UpdatedAt = entity.UpdatedAt,
                    TokenCount = entity.TotalTokens
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading conversations");
            StatusText = "Failed to load conversations";
        }
    }

    private async Task LoadAvailableModelsAsync()
    {
        try
        {
            var models = await _openAIService.GetAvailableModelsAsync();
            AvailableModels.Clear();
            foreach (var model in models)
            {
                AvailableModels.Add(model);
            }
            
            if (!AvailableModels.Contains(SelectedModel) && AvailableModels.Count > 0)
            {
                SelectedModel = AvailableModels[0];
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading models");
            AvailableModels.Clear();
            AvailableModels.Add("gpt-5");
            AvailableModels.Add("gpt-5-mini");
        }
    }

    private async Task SaveCurrentConversationAsync()
    {
        if (CurrentConversation == null) 
        {
            Console.WriteLine("SaveCurrentConversationAsync: CurrentConversation is null, returning");
            return;
        }

        try
        {
            Console.WriteLine($"SaveCurrentConversationAsync: Saving {CurrentConversation.Conversation.Title} with {CurrentConversation.Conversation.Messages.Count} messages");
            
            // Log details of each message
            foreach (var msg in CurrentConversation.Conversation.Messages)
            {
                var content = msg.Content.FirstOrDefault()?.Text ?? "[empty]";
                Console.WriteLine($"  - {msg.Role}: {content.Substring(0, Math.Min(50, content.Length))} (ID: {msg.Id})");
            }
            
            var entity = MapModelToEntity(CurrentConversation.Conversation);
            Console.WriteLine($"Mapped to entity with {entity.Messages.Count} messages");
            
            if (Conversations.Any(c => c.Id == entity.Id))
            {
                await _conversationRepository.UpdateAsync(entity);
                Console.WriteLine("Updated existing conversation successfully");
                StatusText = "Conversation saved";
            }
            else
            {
                await _conversationRepository.CreateAsync(entity);
                Console.WriteLine("Created new conversation successfully");
                StatusText = "Conversation saved";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving conversation");
            StatusText = "Failed to save conversation";
            Console.WriteLine($"Error saving conversation: {ex.Message}");
            Console.WriteLine($"Stack trace: {ex.StackTrace}");
            
            // Log inner exception if present
            if (ex.InnerException != null)
            {
                Console.WriteLine($"Inner exception: {ex.InnerException.Message}");
                Console.WriteLine($"Inner stack trace: {ex.InnerException.StackTrace}");
            }
        }
    }

    private void UpdateTokenCounts()
    {
        if (CurrentConversation != null)
        {
            TotalTokens = CurrentConversation.Conversation.TotalTokens;
            
            // Get the last assistant message's token count for the current turn
            var lastAssistantMessage = CurrentConversation.Conversation.Messages
                .Where(m => m.Role == "assistant")
                .LastOrDefault();
            
            CurrentTurnTokens = lastAssistantMessage?.TokenCount ?? 0;
            
            // If we're currently streaming, use the streaming token count instead
            if (CurrentConversation.IsGenerating && CurrentConversation.StreamingTokenCount > 0)
            {
                CurrentTurnTokens = CurrentConversation.StreamingTokenCount;
            }
        }
        else
        {
            TotalTokens = 0;
            CurrentTurnTokens = 0;
        }
    }

    private Conversation MapEntityToModel(Data.Entities.ConversationEntity entity)
    {
        Console.WriteLine($"MapEntityToModel: Starting with {entity.Messages.Count} messages");
        
        var conversation = new Conversation
        {
            Id = entity.Id,
            Title = entity.Title,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt,
            Model = entity.Model,
            TotalTokens = entity.TotalTokens,
            ParentConversationId = entity.ParentConversationId
        };

        if (!string.IsNullOrEmpty(entity.Settings))
        {
            conversation.Settings = System.Text.Json.JsonSerializer.Deserialize<ConversationSettings>(entity.Settings) 
                ?? new ConversationSettings();
        }

        // Track unique messages to avoid duplicates
        var seenMessageIds = new HashSet<Guid>();
        
        foreach (var msgEntity in entity.Messages.OrderBy(m => m.OrderIndex))
        {
            // Skip duplicate messages
            if (seenMessageIds.Contains(msgEntity.Id))
            {
                Console.WriteLine($"  Skipping duplicate message in MapEntityToModel: {msgEntity.Id}");
                continue;
            }
            seenMessageIds.Add(msgEntity.Id);
            
            var message = new Message
            {
                Id = msgEntity.Id,
                Role = msgEntity.Role,
                Timestamp = msgEntity.Timestamp,
                TokenCount = msgEntity.TokenCount,
                ParentMessageId = msgEntity.ParentMessageId
            };

            message.Content.Add(new ContentItem
            {
                Type = "text",
                Text = msgEntity.Content
            });

            conversation.Messages.Add(message);
            Console.WriteLine($"  Added message: {message.Role} (ID: {message.Id}) - {msgEntity.Content.Substring(0, Math.Min(50, msgEntity.Content.Length))}");
        }

        Console.WriteLine($"MapEntityToModel: Returning conversation with {conversation.Messages.Count} messages");
        return conversation;
    }

    private Data.Entities.ConversationEntity MapModelToEntity(Conversation model)
    {
        Console.WriteLine($"MapModelToEntity: Starting with {model.Messages.Count} messages in model");
        
        var entity = new Data.Entities.ConversationEntity
        {
            Id = model.Id,
            Title = model.Title,
            CreatedAt = model.CreatedAt,
            UpdatedAt = model.UpdatedAt,
            Model = model.Model,
            TotalTokens = model.TotalTokens,
            ParentConversationId = model.ParentConversationId,
            Settings = System.Text.Json.JsonSerializer.Serialize(model.Settings)
        };

        var orderIndex = 0;
        foreach (var msg in model.Messages)
        {
            var msgEntity = new Data.Entities.MessageEntity
            {
                Id = msg.Id == Guid.Empty ? Guid.NewGuid() : msg.Id,
                ConversationId = entity.Id,
                Role = msg.Role,
                Content = msg.Content.FirstOrDefault()?.Text ?? string.Empty,
                Timestamp = msg.Timestamp,
                TokenCount = msg.TokenCount,
                ParentMessageId = msg.ParentMessageId,
                OrderIndex = orderIndex++
            };
            entity.Messages.Add(msgEntity);
            Console.WriteLine($"  Added entity message: {msgEntity.Role} - ID: {msgEntity.Id} - {msgEntity.Content.Substring(0, Math.Min(50, msgEntity.Content.Length))}");
        }

        Console.WriteLine($"MapModelToEntity: Returning entity with {entity.Messages.Count} messages");
        return entity;
    }
}

public partial class ConversationListItemViewModel : ObservableObject
{
    [ObservableProperty]
    private Guid _id;

    [ObservableProperty]
    private string _title = string.Empty;

    [ObservableProperty]
    private DateTime _updatedAt;

    [ObservableProperty]
    private int _tokenCount;

    [ObservableProperty]
    private bool _isSelectedForMerge = false;
}