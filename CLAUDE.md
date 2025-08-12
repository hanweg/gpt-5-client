# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Development Commands

### Building the Application
```bash
dotnet build
```

### Running the Application
```bash
dotnet run --project ChatGPT5Client.WPF
```

### Database Migrations (Entity Framework)
```bash
# Add a new migration
dotnet ef migrations add <MigrationName> --project ChatGPT5Client.Data

# Update the database
dotnet ef database update --project ChatGPT5Client.Data
```

### Testing
- No test framework is currently configured
- Use the Debug Console (F12 in the app) to monitor API calls and responses

## Architecture Overview

This is a multi-project .NET 9.0 solution implementing a GPT-5 client with WPF UI:

### Project Structure
- **ChatGPT5Client.WPF**: WPF UI layer with MVVM pattern using CommunityToolkit.Mvvm
- **ChatGPT5Client.Core**: Shared business logic and domain models
- **ChatGPT5Client.Data**: Data access layer using Entity Framework Core with SQLite
- **ChatGPT5Client.ApiClient**: OpenAI API integration with SSE streaming support

### Key Architectural Patterns
- **MVVM Pattern**: ViewModels handle UI logic, Views are declarative XAML
- **Dependency Injection**: Uses Microsoft.Extensions.DependencyInjection
- **Repository Pattern**: Data access abstracted through IRepository interfaces
- **Service Layer**: Business logic encapsulated in service classes

### Core Components
- **OpenAIService**: Handles API communication with streaming support via SSE
- **ChatDbContext**: Entity Framework context with conversation, message, and template entities
- **ConversationViewModel**: Primary chat interface logic
- **MainWindowViewModel**: Application state management

### Data Flow
1. User input → ConversationViewModel
2. ViewModel → OpenAIService (via streaming)
3. SSE events → Real-time UI updates
4. Conversation data → Repository → Entity Framework → SQLite

### Key Features
- **Streaming Responses**: Real-time SSE-based message streaming
- **Conversation Forking**: Branch conversations at any message
- **Token Tracking**: Real-time token counting in status bar
- **API Key Security**: Uses Windows Data Protection API for secure storage
- **Debug Console**: F12 opens API request/response monitoring

### Database Schema
- Conversations can have parent-child relationships (forking)
- Messages support threading with ParentMessage relationships
- Prompt templates are seeded with default system prompts
- Full conversation history tracking with merge/fork metadata

### UI Framework
- WPF with Material Design themes
- Custom controls for Loom visualization (work in progress)
- Converters for data binding (EqualityConverter, InverseBoolConverter, etc.)
- Traditional menu bar with keyboard shortcuts

## Development Notes

- The application expects .NET 9.0 runtime
- SQLite database is created automatically on first run
- API keys are stored in `%LOCALAPPDATA%\ChatGPT5Client\`
- The "Loom" visualization system is partially implemented
- Streaming uses a custom SSE parser for OpenAI's response format