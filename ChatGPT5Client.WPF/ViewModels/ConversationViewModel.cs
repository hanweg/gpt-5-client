using System;
using System.Collections.ObjectModel;
using System.Text;
using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ChatGPT5Client.Core.Models;
using ChatGPT5Client.ApiClient.Services;
using ChatGPT5Client.ApiClient.Models;
using Microsoft.Extensions.Logging;

namespace ChatGPT5Client.WPF.ViewModels;

public partial class ConversationViewModel : ObservableObject
{
    private readonly IOpenAIService _openAIService;
    private readonly ILogger _logger;
    private CancellationTokenSource? _streamingCts;

    public Guid Id => Conversation.Id;
    public Conversation Conversation { get; }

    [ObservableProperty]
    private ObservableCollection<MessageViewModel> _messages = new();

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SendMessageCommand))]
    private string _userInput = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SendMessageCommand))]
    private bool _isGenerating;

    [ObservableProperty]
    private int _streamingTokenCount;

    public event EventHandler<int>? TokensStreamed;
    public event EventHandler<string>? ErrorOccurred;
    public event EventHandler? MessageAdded;  // Changed to be more specific

    public ConversationViewModel(Conversation conversation, IOpenAIService openAIService, ILogger logger)
    {
        Conversation = conversation;
        _openAIService = openAIService;
        _logger = logger;

        LoadMessages();
    }

    [RelayCommand(CanExecute = nameof(CanSendMessage))]
    private async Task SendMessage()
    {
        _logger.LogInformation("SendMessage command executed. UserInput: '{UserInput}'", UserInput);
        
        if (string.IsNullOrWhiteSpace(UserInput)) 
        {
            _logger.LogWarning("SendMessage aborted - UserInput is empty");
            return;
        }

        var userMessage = new Message
        {
            Role = "user",
            Timestamp = DateTime.UtcNow
        };
        userMessage.Content.Add(new ContentItem
        {
            Type = "text",
            Text = UserInput
        });

        Conversation.Messages.Add(userMessage);
        Messages.Add(new MessageViewModel(userMessage));

        var inputText = UserInput;
        UserInput = string.Empty;
        
        // Notify that user message was added
        Console.WriteLine($"User message added: {inputText.Substring(0, Math.Min(50, inputText.Length))}");
        MessageAdded?.Invoke(this, EventArgs.Empty);

        await GenerateResponseAsync(inputText);
    }

    private bool CanSendMessage() => !IsGenerating && !string.IsNullOrWhiteSpace(UserInput);

    [RelayCommand]
    private void StopGeneration()
    {
        _streamingCts?.Cancel();
    }

    private async Task GenerateResponseAsync(string userInput)
    {
        IsGenerating = true;
        StreamingTokenCount = 0;
        _streamingCts = new CancellationTokenSource();

        try
        {
            var request = BuildRequest();
            var assistantMessage = new Message
            {
                Role = "assistant",
                Timestamp = DateTime.UtcNow
            };
            
            var assistantViewModel = new MessageViewModel(assistantMessage);
            Messages.Add(assistantViewModel);
            // DON'T add to Conversation.Messages yet - wait until we have content!

            var contentBuilder = new StringBuilder();
            var currentContentItem = new ContentItem { Type = "text", Text = "" };
            assistantMessage.Content.Add(currentContentItem);
            
            bool responseSaved = false;  // Track if we've already saved this response
            bool messageAddedToConversation = false; // Track if message is in conversation
            bool needToSave = false; // Flag to trigger save after loop

            await foreach (var streamEvent in _openAIService.CreateResponseStreamAsync(request, _streamingCts.Token))
            {
                switch (streamEvent)
                {
                    case ContentBlockDeltaEvent deltaEvent:
                        if (!string.IsNullOrEmpty(deltaEvent.Data.Delta))
                        {
                            contentBuilder.Append(deltaEvent.Data.Delta);
                            currentContentItem.Text = contentBuilder.ToString();
                            assistantViewModel.UpdateContent(currentContentItem.Text);
                            StreamingTokenCount++;
                            TokensStreamed?.Invoke(this, StreamingTokenCount);
                            
                            // Add to conversation as soon as we have some content
                            if (!messageAddedToConversation && contentBuilder.Length > 0)
                            {
                                Conversation.Messages.Add(assistantMessage);
                                messageAddedToConversation = true;
                                Console.WriteLine("Added assistant message to conversation on first content");
                            }
                        }
                        break;

                    case ResponseDoneEvent doneEvent:
                        if (doneEvent.Data.Usage != null)
                        {
                            assistantMessage.TokenCount = doneEvent.Data.Usage.OutputTokens;
                            Conversation.TotalTokens += doneEvent.Data.Usage.TotalTokens;
                        }
                        
                        // Verify we actually have content before saving
                        var messageContent = assistantMessage.Content.FirstOrDefault()?.Text ?? "";
                        Console.WriteLine($"ResponseDoneEvent - Assistant message content length: {messageContent.Length}");
                        
                        if (messageContent.Length > 0 && !responseSaved)
                        {
                            Console.WriteLine($"ResponseDoneEvent - Content preview: {messageContent.Substring(0, Math.Min(50, messageContent.Length))}");
                            // Add to conversation if not already added
                            if (!messageAddedToConversation)
                            {
                                Conversation.Messages.Add(assistantMessage);
                                messageAddedToConversation = true;
                                Console.WriteLine("Added assistant message to conversation on ResponseDoneEvent");
                            }
                            // Mark that we need to save after the loop
                            needToSave = true;
                        }
                        else if (messageContent.Length == 0)
                        {
                            Console.WriteLine("WARNING: ResponseDoneEvent fired but assistant message has no content!");
                        }
                        break;
                }
            }
            
            // Handle save if ResponseDoneEvent triggered it
            if (needToSave && !responseSaved)
            {
                await Task.Delay(100); // Small delay to ensure content is fully set
                MessageAdded?.Invoke(this, EventArgs.Empty);
                responseSaved = true;
            }
            
            // After streaming completes, ensure we save if we have content and haven't saved yet
            var finalContent = assistantMessage.Content.FirstOrDefault()?.Text ?? "";
            if (finalContent.Length > 0)
            {
                // Make sure message is in conversation
                if (!messageAddedToConversation)
                {
                    Conversation.Messages.Add(assistantMessage);
                    messageAddedToConversation = true;
                    Console.WriteLine("Added assistant message to conversation after streaming");
                }
                
                // Save if not already saved
                if (!responseSaved)
                {
                    Console.WriteLine($"Streaming complete - Final content length: {finalContent.Length}");
                    Console.WriteLine($"Final content preview: {finalContent.Substring(0, Math.Min(50, finalContent.Length))}");
                    // Small delay to ensure content is fully set
                    await Task.Delay(100);
                    // Trigger save after streaming is complete
                    MessageAdded?.Invoke(this, EventArgs.Empty);
                    responseSaved = true;
                }
                else
                {
                    Console.WriteLine("Response already saved via ResponseDoneEvent");
                }
            }
            else
            {
                Console.WriteLine("WARNING: Streaming completed but assistant message has no content!");
                // Remove the empty message from UI
                Messages.Remove(assistantViewModel);
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Response generation cancelled");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating response");
            ErrorOccurred?.Invoke(this, $"Error: {ex.Message}");
        }
        finally
        {
            IsGenerating = false;
            _streamingCts?.Dispose();
            _streamingCts = null;
        }
    }

    private ResponseRequest BuildRequest()
    {
        var request = new ResponseRequest
        {
            Model = Conversation.Model,
            MaxOutputTokens = Conversation.Settings.MaxTokens,
            Stream = true
        };

        // Only add temperature and top_p for models that support them
        // gpt-5, gpt-5-nano, o1, o3 and similar models don't support these parameters
        if (!Conversation.Model.StartsWith("gpt-5") && !Conversation.Model.StartsWith("o1") && !Conversation.Model.StartsWith("o3") && !Conversation.Model.StartsWith("o4"))
        {
            request.Temperature = Conversation.Settings.Temperature;
            request.TopP = Conversation.Settings.TopP;
        }

        // Set system message as instructions
        if (!string.IsNullOrEmpty(Conversation.Settings.SystemMessage))
        {
            request.Instructions = Conversation.Settings.SystemMessage;
        }

        var messagesToInclude = Conversation.Messages
            .TakeLast(Conversation.Settings.MessageHistoryLimit)
            .ToList();

        foreach (var message in messagesToInclude)
        {
            var inputItem = new ApiInputItem
            {
                Type = "message",
                Role = message.Role,
                Content = new List<ApiContentItem>()
            };

            foreach (var content in message.Content)
            {
                if (content.Type == "text" && !string.IsNullOrEmpty(content.Text))
                {
                    // Use "input_text" for user messages, "output_text" for assistant messages
                    var contentType = message.Role == "user" ? "input_text" : "output_text";
                    
                    inputItem.Content.Add(new ApiContentItem
                    {
                        Type = contentType,
                        Text = content.Text
                    });
                }
                else if (content.Type == "image" && content.Image != null)
                {
                    inputItem.Content.Add(new ApiContentItem
                    {
                        Type = "input_image",
                        Image = new ApiImageContent
                        {
                            Source = new ApiImageSource
                            {
                                Type = "base64",
                                Data = content.Image.Base64,
                                MediaType = content.Image.MimeType
                            }
                        }
                    });
                }
            }

            if (inputItem.Content.Count > 0)
            {
                request.Input.Add(inputItem);
            }
        }

        return request;
    }

    private void LoadMessages()
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            Messages.Clear();
            
            // Track unique messages to avoid duplicates
            var addedMessageIds = new HashSet<Guid>();
            
            foreach (var message in Conversation.Messages)
            {
                // Skip if we've already added this message (avoid duplicates)
                if (message.Id != Guid.Empty && addedMessageIds.Contains(message.Id))
                {
                    Console.WriteLine($"Skipping duplicate message ID: {message.Id}");
                    continue;
                }
                
                var vm = new MessageViewModel(message);
                Messages.Add(vm);
                
                if (message.Id != Guid.Empty)
                {
                    addedMessageIds.Add(message.Id);
                }
                
                Console.WriteLine($"Added message: {vm.Role} - {vm.DisplayContent.Substring(0, Math.Min(50, vm.DisplayContent.Length))}");
            }
            
            _logger.LogInformation($"Loaded {Messages.Count} messages into view");
            Console.WriteLine($"ConversationViewModel.LoadMessages: Loaded {Messages.Count} messages");
            
            // Force UI update
            OnPropertyChanged(nameof(Messages));
        });
    }
}

public partial class MessageViewModel : ObservableObject
{
    private readonly Message _message;

    [ObservableProperty]
    private string _displayContent = string.Empty;

    public string Role => _message.Role;
    public DateTime Timestamp => _message.Timestamp;
    public int TokenCount => _message.TokenCount;
    public bool IsUser => Role == "user";
    public bool IsAssistant => Role == "assistant";
    public bool IsSystem => Role == "system";

    public MessageViewModel(Message message)
    {
        _message = message;
        UpdateDisplayContent();
    }

    public void UpdateContent(string content)
    {
        if (_message.Content.Count > 0)
        {
            _message.Content[0].Text = content;
        }
        UpdateDisplayContent();
    }

    private void UpdateDisplayContent()
    {
        var textContent = _message.Content.FirstOrDefault(c => c.Type == "text");
        DisplayContent = textContent?.Text ?? string.Empty;
    }
}