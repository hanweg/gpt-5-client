using System;

namespace ChatGPT5Client.Core.Models;

public class Message
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Role { get; set; } = string.Empty;
    public List<ContentItem> Content { get; set; } = new();
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public int TokenCount { get; set; }
    public Guid? ParentMessageId { get; set; }
    public List<Guid> ChildMessageIds { get; set; } = new();
}

public class ContentItem
{
    public string Type { get; set; } = "text";
    public string? Text { get; set; }
    public ImageContent? Image { get; set; }
}

public class ImageContent
{
    public string? Url { get; set; }
    public string? Base64 { get; set; }
    public string? MimeType { get; set; }
}