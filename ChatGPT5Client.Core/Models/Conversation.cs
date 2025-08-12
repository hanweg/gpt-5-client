using System;

namespace ChatGPT5Client.Core.Models;

public class Conversation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = "New Conversation";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public List<Message> Messages { get; set; } = new();
    public string Model { get; set; } = "gpt-5";
    public ConversationSettings Settings { get; set; } = new();
    public int TotalTokens { get; set; }
    public Guid? ParentConversationId { get; set; }
    public List<Guid> ChildConversationIds { get; set; } = new();
}

public class ConversationSettings
{
    public double Temperature { get; set; } = 0.7;
    public double TopP { get; set; } = 1.0;
    public int MaxTokens { get; set; } = 4096;
    public List<string> StopSequences { get; set; } = new();
    public string? SystemMessage { get; set; }
    public int MessageHistoryLimit { get; set; } = 20;
    public bool AutoSummarize { get; set; } = false;
    public int AutoSummarizeThreshold { get; set; } = 10000;
}