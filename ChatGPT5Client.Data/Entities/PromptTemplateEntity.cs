using System;
using System.ComponentModel.DataAnnotations;

namespace ChatGPT5Client.Data.Entities;

public class PromptTemplateEntity
{
    [Key]
    public Guid Id { get; set; }
    
    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;
    
    [MaxLength(1000)]
    public string? Description { get; set; }
    
    [Required]
    public string SystemPrompt { get; set; } = string.Empty;
    
    public string? InitialUserPrompt { get; set; }
    
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    
    public bool IsDefault { get; set; }
    public bool IsBuiltIn { get; set; }
    
    [MaxLength(100)]
    public string? Category { get; set; }
    
    public string? Settings { get; set; }
}