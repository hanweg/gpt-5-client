using System;
using System.ComponentModel.DataAnnotations;

namespace ChatGPT5Client.Data.Entities;

public class ConversationEntity
{
    [Key]
    public Guid Id { get; set; }
    
    [Required]
    [MaxLength(500)]
    public string Title { get; set; } = string.Empty;
    
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    
    [MaxLength(100)]
    public string Model { get; set; } = string.Empty;
    
    public int TotalTokens { get; set; }
    public Guid? ParentConversationId { get; set; }
    
    public string? Settings { get; set; }
    
    public virtual ICollection<MessageEntity> Messages { get; set; } = new List<MessageEntity>();
    public virtual ICollection<ConversationForkEntity> ChildForks { get; set; } = new List<ConversationForkEntity>();
    public virtual ConversationEntity? ParentConversation { get; set; }
}

public class MessageEntity
{
    [Key]
    public Guid Id { get; set; }
    
    public Guid ConversationId { get; set; }
    
    [Required]
    [MaxLength(50)]
    public string Role { get; set; } = string.Empty;
    
    [Required]
    public string Content { get; set; } = string.Empty;
    
    public DateTime Timestamp { get; set; }
    public int TokenCount { get; set; }
    public Guid? ParentMessageId { get; set; }
    public int OrderIndex { get; set; }
    
    public virtual ConversationEntity Conversation { get; set; } = null!;
    public virtual MessageEntity? ParentMessage { get; set; }
    public virtual ICollection<MessageEntity> ChildMessages { get; set; } = new List<MessageEntity>();
}

public class ConversationForkEntity
{
    [Key]
    public Guid Id { get; set; }
    
    public Guid ParentConversationId { get; set; }
    public Guid ChildConversationId { get; set; }
    public DateTime ForkedAt { get; set; }
    public Guid? ForkPointMessageId { get; set; }
    
    public virtual ConversationEntity ParentConversation { get; set; } = null!;
    public virtual ConversationEntity ChildConversation { get; set; } = null!;
}

public class ConversationMergeEntity
{
    [Key]
    public Guid Id { get; set; }
    
    public Guid ResultConversationId { get; set; }
    public DateTime MergedAt { get; set; }
    public string MergeStrategy { get; set; } = "chronological"; // chronological, alternate, manual
    
    public virtual ConversationEntity ResultConversation { get; set; } = null!;
    public virtual ICollection<ConversationMergeSourceEntity> Sources { get; set; } = new List<ConversationMergeSourceEntity>();
}

public class ConversationMergeSourceEntity
{
    [Key]
    public Guid Id { get; set; }
    
    public Guid MergeId { get; set; }
    public Guid SourceConversationId { get; set; }
    public int OrderIndex { get; set; }
    
    public virtual ConversationMergeEntity Merge { get; set; } = null!;
    public virtual ConversationEntity SourceConversation { get; set; } = null!;
}