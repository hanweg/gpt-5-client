using Microsoft.EntityFrameworkCore;
using ChatGPT5Client.Data.Entities;

namespace ChatGPT5Client.Data.Context;

public class ChatDbContext : DbContext
{
    public DbSet<ConversationEntity> Conversations { get; set; }
    public DbSet<MessageEntity> Messages { get; set; }
    public DbSet<ConversationForkEntity> ConversationForks { get; set; }
    public DbSet<ConversationMergeEntity> ConversationMerges { get; set; }
    public DbSet<ConversationMergeSourceEntity> ConversationMergeSources { get; set; }
    public DbSet<PromptTemplateEntity> PromptTemplates { get; set; }

    public ChatDbContext(DbContextOptions<ChatDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ConversationEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(500);
            entity.Property(e => e.Model).HasMaxLength(100);
            
            entity.HasOne(e => e.ParentConversation)
                .WithMany()
                .HasForeignKey(e => e.ParentConversationId)
                .OnDelete(DeleteBehavior.SetNull);
            
            entity.HasMany(e => e.Messages)
                .WithOne(m => m.Conversation)
                .HasForeignKey(m => m.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => e.CreatedAt);
            entity.HasIndex(e => e.UpdatedAt);
        });

        modelBuilder.Entity<MessageEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Role).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Content).IsRequired();
            
            entity.HasOne(e => e.ParentMessage)
                .WithMany(m => m.ChildMessages)
                .HasForeignKey(e => e.ParentMessageId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasIndex(e => new { e.ConversationId, e.OrderIndex });
            entity.HasIndex(e => e.Timestamp);
        });

        modelBuilder.Entity<ConversationForkEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            
            entity.HasOne(e => e.ParentConversation)
                .WithMany(c => c.ChildForks)
                .HasForeignKey(e => e.ParentConversationId)
                .OnDelete(DeleteBehavior.Cascade);
            
            entity.HasOne(e => e.ChildConversation)
                .WithMany()
                .HasForeignKey(e => e.ChildConversationId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => e.ParentConversationId);
            entity.HasIndex(e => e.ChildConversationId);
        });

        modelBuilder.Entity<ConversationMergeEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.MergeStrategy).HasMaxLength(50);
            
            entity.HasOne(e => e.ResultConversation)
                .WithMany()
                .HasForeignKey(e => e.ResultConversationId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => e.ResultConversationId);
            entity.HasIndex(e => e.MergedAt);
        });

        modelBuilder.Entity<ConversationMergeSourceEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            
            entity.HasOne(e => e.Merge)
                .WithMany(m => m.Sources)
                .HasForeignKey(e => e.MergeId)
                .OnDelete(DeleteBehavior.Cascade);
            
            entity.HasOne(e => e.SourceConversation)
                .WithMany()
                .HasForeignKey(e => e.SourceConversationId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => new { e.MergeId, e.OrderIndex });
            entity.HasIndex(e => e.SourceConversationId);
        });

        modelBuilder.Entity<PromptTemplateEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.SystemPrompt).IsRequired();
            entity.Property(e => e.Category).HasMaxLength(100);

            entity.HasIndex(e => e.Name);
            entity.HasIndex(e => e.Category);
        });

        SeedBuiltInTemplates(modelBuilder);
    }

    private void SeedBuiltInTemplates(ModelBuilder modelBuilder)
    {
        var templates = new[]
        {
            new PromptTemplateEntity
            {
                Id = Guid.Parse("00000000-0000-0000-0000-000000000001"),
                Name = "General Assistant",
                Description = "A helpful, harmless, and honest AI assistant",
                SystemPrompt = "You are a helpful, harmless, and honest AI assistant. Always strive to provide accurate, relevant, and safe information.",
                Category = "General",
                IsBuiltIn = true,
                IsDefault = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },
            new PromptTemplateEntity
            {
                Id = Guid.Parse("00000000-0000-0000-0000-000000000002"),
                Name = "Code Assistant",
                Description = "Specialized in programming and software development",
                SystemPrompt = "You are an expert programming assistant. Help users with coding questions, debugging, best practices, and software architecture. Provide clear explanations and well-commented code examples.",
                Category = "Programming",
                IsBuiltIn = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },
            new PromptTemplateEntity
            {
                Id = Guid.Parse("00000000-0000-0000-0000-000000000003"),
                Name = "Creative Writer",
                Description = "Assists with creative writing and storytelling",
                SystemPrompt = "You are a creative writing assistant. Help users with storytelling, character development, plot creation, and various forms of creative writing. Be imaginative and inspiring.",
                Category = "Creative",
                IsBuiltIn = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            }
        };

        modelBuilder.Entity<PromptTemplateEntity>().HasData(templates);
    }
}