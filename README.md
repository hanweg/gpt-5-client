# GPT-5 Chat Client for Windows

A modern Windows desktop application for interacting with OpenAI's GPT-5 API, built with WPF and .NET 9.0.

## Features

### Core Functionality
- **API Key Management**: Secure storage of API keys using Windows Data Protection API
- **Real-time Streaming**: SSE-based streaming for live response generation
- **Model Selection**: Dynamic fetching and selection of available GPT-5 models
- **Token Tracking**: Real-time token counting and usage monitoring
- **Conversation Management**: Save, load, and organize chat sessions
- **Conversation Forking**: Branch conversations at any point for exploration
- **Debug Console**: View raw API requests and responses for debugging

### User Interface
- **Traditional Menu Bar**: Organized menu system for all features
- **Sidebar Navigation**: Quick access to conversation history
- **Modern Chat Interface**: Message bubbles with role differentiation
- **Status Bar**: Real-time token counts and system status
- **Material Design**: Clean, modern UI with Material Design themes

## Prerequisites

- Windows 11 or Windows 10
- .NET 9.0 SDK or later
- OpenAI API key with access to GPT-5 models

## Installation

1. Clone the repository
2. Navigate to the project directory
3. Build the solution:
   ```bash
   dotnet build
   ```

## Running the Application

```bash
dotnet run --project ChatGPT5Client.WPF
```

Or open the solution in Visual Studio and press F5.

## First-Time Setup

1. On first launch, you'll be prompted to enter your OpenAI API key
2. The API key dialog will appear automatically
3. Enter your API key (starts with `sk-`)
4. Optionally enter Organization ID and Project ID
5. Click "Test Connection" to verify the key works
6. Click "Save" to store the key securely

## Using the Application

### Menu Structure

#### File Menu
- **New Conversation** (Ctrl+N): Start a fresh chat session
- **Open/Save Conversation**: Manage saved conversations
- **Export**: Export chats as Markdown, Text, or JSON
- **Exit** (Alt+F4): Close the application

#### Edit Menu
- **Fork Conversation**: Create a branch from the current conversation
- **Clear Conversation**: Remove all messages from current chat

#### View Menu
- **Toggle Sidebar** (F9): Show/hide the conversation list
- **Show Loom**: View conversation flow visualization
- **Debug Console** (F12): View API calls and responses

#### Model Menu
- **Get Available Models**: Refresh the list of available GPT-5 models
- **Select Model**: Choose which GPT-5 variant to use

#### Settings Menu
- **API Key Configuration**: Update your OpenAI API credentials
- **Prompt Templates**: Manage system prompts (coming soon)
- **Conversation Settings**: Configure chat parameters

### Debug Console

Press F12 to open the debug console, which shows:
- All API requests (method, URL, headers, body)
- API responses with status codes
- Streaming events as they arrive
- Timestamps for all operations

### Token Tracking

The status bar displays:
- **Total Tokens**: Cumulative tokens for the entire conversation
- **Current Turn**: Tokens used in the last exchange
- **Streaming Indicator**: Shows when responses are being generated

## Project Structure

```
ChatGPT5Client/
├── ChatGPT5Client.WPF/          # WPF UI layer
├── ChatGPT5Client.Core/         # Shared business logic
├── ChatGPT5Client.Data/         # Data access with Entity Framework
└── ChatGPT5Client.ApiClient/    # OpenAI API integration
```

## Security

- API keys are encrypted using Windows Data Protection API
- Keys are stored locally in `%LOCALAPPDATA%\ChatGPT5Client\`
- No API keys are transmitted except to OpenAI's servers

## Troubleshooting

### API Key Issues
- Ensure your API key starts with `sk-`
- Verify you have access to GPT-5 models in your OpenAI account
- Check the debug console (F12) for detailed error messages

### Connection Problems
- Check your internet connection
- Verify OpenAI API is accessible
- Review firewall/proxy settings if in corporate environment

### Building Issues
- Ensure .NET 9.0 SDK is installed: `dotnet --version`
- Restore packages: `dotnet restore`
- Clean and rebuild: `dotnet clean && dotnet build`

## Future Enhancements

- The Loom visualization for conversation flow
- Prompt template management UI
- Export functionality implementation
- File attachments and image support
- Compression and summarization tools

## License

This project is provided as-is for educational and development purposes.

## Support

For issues or questions, please check the debug console (F12) for detailed error information.