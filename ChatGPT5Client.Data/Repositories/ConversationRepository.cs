using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using ChatGPT5Client.Data.Context;
using ChatGPT5Client.Data.Entities;

namespace ChatGPT5Client.Data.Repositories;

public class ConversationRepository : IConversationRepository
{
    private readonly ChatDbContext _context;

    public ConversationRepository(ChatDbContext context)
    {
        _context = context;
    }

    public async Task<ConversationEntity?> GetByIdAsync(Guid id, bool includeMessages = false)
    {
        var query = _context.Conversations.AsQueryable();
        
        if (includeMessages)
        {
            query = query.Include(c => c.Messages);
        }

        var result = await query.FirstOrDefaultAsync(c => c.Id == id);
        
        // Sort messages after loading
        if (result != null && includeMessages)
        {
            result.Messages = result.Messages.OrderBy(m => m.OrderIndex).ToList();
        }
        
        return result;
    }

    public async Task<List<ConversationEntity>> GetAllAsync(int limit = 100)
    {
        return await _context.Conversations
            .OrderByDescending(c => c.UpdatedAt)
            .Take(limit)
            .ToListAsync();
    }

    public async Task<List<ConversationEntity>> GetRecentAsync(int count = 20)
    {
        return await _context.Conversations
            .OrderByDescending(c => c.UpdatedAt)
            .Take(count)
            .ToListAsync();
    }

    public async Task<ConversationEntity> CreateAsync(ConversationEntity conversation)
    {
        Console.WriteLine($"CreateAsync called for conversation {conversation.Id} with {conversation.Messages?.Count ?? 0} messages");
        
        // Clear all tracked entities to avoid conflicts
        _context.ChangeTracker.Clear();
        
        // Ensure we have a unique ID
        if (conversation.Id == Guid.Empty)
        {
            conversation.Id = Guid.NewGuid();
        }
        
        conversation.CreatedAt = DateTime.UtcNow;
        conversation.UpdatedAt = DateTime.UtcNow;
        
        // Process messages - they come as MessageEntity from MapModelToEntity
        foreach (var message in conversation.Messages)
        {
            if (message.Id == Guid.Empty)
            {
                message.Id = Guid.NewGuid();
            }
            message.ConversationId = conversation.Id;
            Console.WriteLine($"Processing message for create: {message.Role} - ID: {message.Id}");
        }
        
        // Add the conversation with its messages
        _context.Conversations.Add(conversation);
        
        // Explicitly track messages
        foreach (var message in conversation.Messages)
        {
            _context.Entry(message).State = EntityState.Added;
        }
        
        Console.WriteLine($"About to save new conversation with {conversation.Messages.Count} messages");
        await _context.SaveChangesAsync();
        Console.WriteLine($"CreateAsync SaveChangesAsync completed successfully");
        
        return conversation;
    }

    public async Task<ConversationEntity> UpdateAsync(ConversationEntity conversation)
    {
        Console.WriteLine($"UpdateAsync called for conversation {conversation.Id} with {conversation.Messages?.Count ?? 0} messages");
        
        // Clear all tracked entities to avoid conflicts
        _context.ChangeTracker.Clear();
        
        // Now work with a fresh entity from database
        var existingEntity = await _context.Conversations
            .Include(c => c.Messages)
            .FirstOrDefaultAsync(c => c.Id == conversation.Id);
        
        if (existingEntity != null)
        {
            Console.WriteLine($"Found existing entity with {existingEntity.Messages.Count} messages in database");
            
            // Update the existing entity properties
            existingEntity.Title = conversation.Title;
            existingEntity.Model = conversation.Model;
            existingEntity.Settings = conversation.Settings;
            existingEntity.TotalTokens = conversation.TotalTokens;
            existingEntity.UpdatedAt = DateTime.UtcNow;
            
            // Handle messages more intelligently
            if (conversation.Messages != null && conversation.Messages.Any())
            {
                // Get existing message IDs
                var existingMessageIds = new HashSet<Guid>(existingEntity.Messages.Select(m => m.Id));
                
                // Add only new messages (messages not already in database)
                foreach (var message in conversation.Messages)
                {
                    // Skip if message already exists
                    if (message.Id != Guid.Empty && existingMessageIds.Contains(message.Id))
                    {
                        continue;
                    }
                    
                    // Ensure proper IDs and foreign key for new messages
                    if (message.Id == Guid.Empty)
                    {
                        message.Id = Guid.NewGuid();
                    }
                    message.ConversationId = existingEntity.Id;
                    
                    // Add new message
                    _context.Messages.Add(message);
                    existingEntity.Messages.Add(message);
                    
                    Console.WriteLine($"Adding new message to database: {message.Role} - {message.Content?.Substring(0, Math.Min(50, message.Content?.Length ?? 0))}");
                }
                
                // Update existing messages if their content changed
                foreach (var incomingMessage in conversation.Messages.Where(m => m.Id != Guid.Empty && existingMessageIds.Contains(m.Id)))
                {
                    var existingMessage = existingEntity.Messages.FirstOrDefault(m => m.Id == incomingMessage.Id);
                    if (existingMessage != null && existingMessage.Content != incomingMessage.Content)
                    {
                        existingMessage.Content = incomingMessage.Content;
                        existingMessage.TokenCount = incomingMessage.TokenCount;
                        Console.WriteLine($"Updating existing message: {existingMessage.Role} - {existingMessage.Content?.Substring(0, Math.Min(50, existingMessage.Content?.Length ?? 0))}");
                    }
                }
            }
            
            Console.WriteLine($"About to save. Total messages in entity: {existingEntity.Messages.Count}");
            await _context.SaveChangesAsync();
            Console.WriteLine($"SaveChangesAsync completed successfully");
            return existingEntity;
        }
        else
        {
            // This shouldn't happen in update, but handle it
            throw new InvalidOperationException($"Conversation with ID {conversation.Id} not found for update");
        }
    }

    public async Task DeleteAsync(Guid id)
    {
        // Detach any tracked entities first
        var trackedConversation = _context.ChangeTracker.Entries<ConversationEntity>()
            .FirstOrDefault(e => e.Entity.Id == id);
        
        if (trackedConversation != null)
        {
            trackedConversation.State = EntityState.Detached;
        }
        
        // Detach tracked messages
        var trackedMessages = _context.ChangeTracker.Entries<MessageEntity>()
            .Where(e => e.Entity.ConversationId == id)
            .ToList();
        
        foreach (var entry in trackedMessages)
        {
            entry.State = EntityState.Detached;
        }
        
        // Now fetch and delete
        var conversation = await _context.Conversations
            .Include(c => c.Messages)
            .FirstOrDefaultAsync(c => c.Id == id);
            
        if (conversation != null)
        {
            // Remove all messages first
            _context.Messages.RemoveRange(conversation.Messages);
            
            // Then remove the conversation
            _context.Conversations.Remove(conversation);
            await _context.SaveChangesAsync();
        }
    }

    public async Task<List<ConversationEntity>> SearchAsync(string searchTerm)
    {
        return await _context.Conversations
            .Where(c => c.Title.Contains(searchTerm) || 
                       c.Messages.Any(m => m.Content.Contains(searchTerm)))
            .OrderByDescending(c => c.UpdatedAt)
            .Take(50)
            .ToListAsync();
    }

    public async Task<ConversationEntity> ForkAsync(Guid conversationId, Guid? atMessageId = null)
    {
        var original = await GetByIdAsync(conversationId, true);
        if (original == null)
            throw new ArgumentException("Conversation not found", nameof(conversationId));

        var fork = new ConversationEntity
        {
            Id = Guid.NewGuid(),
            Title = $"{original.Title} (Fork)",
            Model = original.Model,
            Settings = original.Settings,
            ParentConversationId = conversationId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            TotalTokens = 0
        };

        var messagesToCopy = original.Messages.OrderBy(m => m.OrderIndex).AsEnumerable();
        if (atMessageId.HasValue)
        {
            var forkPoint = original.Messages.FirstOrDefault(m => m.Id == atMessageId.Value);
            if (forkPoint != null)
            {
                messagesToCopy = messagesToCopy.Where(m => m.OrderIndex <= forkPoint.OrderIndex);
            }
        }

        var orderIndex = 0;
        foreach (var originalMessage in messagesToCopy)
        {
            var newMessage = new MessageEntity
            {
                Id = Guid.NewGuid(),
                ConversationId = fork.Id,
                Role = originalMessage.Role,
                Content = originalMessage.Content,
                Timestamp = originalMessage.Timestamp,
                TokenCount = originalMessage.TokenCount,
                OrderIndex = orderIndex++
            };
            fork.Messages.Add(newMessage);
            fork.TotalTokens += newMessage.TokenCount;
        }

        _context.Conversations.Add(fork);

        var forkRelation = new ConversationForkEntity
        {
            Id = Guid.NewGuid(),
            ParentConversationId = conversationId,
            ChildConversationId = fork.Id,
            ForkedAt = DateTime.UtcNow,
            ForkPointMessageId = atMessageId
        };
        _context.ConversationForks.Add(forkRelation);

        await _context.SaveChangesAsync();
        return fork;
    }

    public async Task<List<ConversationEntity>> GetForksAsync(Guid parentId)
    {
        return await _context.Conversations
            .Where(c => c.ParentConversationId == parentId)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();
    }

    public async Task<ConversationEntity> MergeAsync(List<Guid> conversationIds, string mergeStrategy = "chronological")
    {
        if (conversationIds == null || conversationIds.Count < 2)
            throw new ArgumentException("At least two conversations are required for merging", nameof(conversationIds));

        // Clear change tracker to avoid conflicts
        _context.ChangeTracker.Clear();

        // Load all source conversations with messages
        var sourceConversations = new List<ConversationEntity>();
        foreach (var id in conversationIds)
        {
            var conversation = await _context.Conversations
                .Include(c => c.Messages)
                .AsNoTracking()  // Don't track these entities
                .FirstOrDefaultAsync(c => c.Id == id);
                
            if (conversation == null)
                throw new ArgumentException($"Conversation with ID {id} not found", nameof(conversationIds));
            sourceConversations.Add(conversation);
        }

        // Create the merged conversation
        var mergedConversation = new ConversationEntity
        {
            Id = Guid.NewGuid(),
            Title = $"Merged: {string.Join(" + ", sourceConversations.Select(c => c.Title).Take(3))}",
            Model = sourceConversations.First().Model,
            Settings = sourceConversations.First().Settings ?? "",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            TotalTokens = 0
        };

        // Merge messages based on strategy
        var mergedMessages = new List<MessageEntity>();
        
        if (mergeStrategy == "chronological")
        {
            // Combine all messages and sort by timestamp
            var allMessages = sourceConversations
                .SelectMany(c => c.Messages)
                .OrderBy(m => m.Timestamp)
                .ToList();

            var orderIndex = 0;
            foreach (var sourceMessage in allMessages)
            {
                var newMessage = new MessageEntity
                {
                    Id = Guid.NewGuid(),
                    ConversationId = mergedConversation.Id,
                    Role = sourceMessage.Role,
                    Content = sourceMessage.Content,
                    Timestamp = sourceMessage.Timestamp,
                    TokenCount = sourceMessage.TokenCount,
                    OrderIndex = orderIndex++
                };
                mergedMessages.Add(newMessage);
                mergedConversation.TotalTokens += newMessage.TokenCount;
            }
        }
        else if (mergeStrategy == "alternate")
        {
            // Alternate between conversations
            var messageQueues = sourceConversations
                .Select(c => c.Messages.OrderBy(m => m.OrderIndex).ToList())
                .ToList();
            
            var orderIndex = 0;
            var maxMessages = messageQueues.Max(q => q.Count);
            
            for (int i = 0; i < maxMessages; i++)
            {
                foreach (var queue in messageQueues)
                {
                    if (i < queue.Count)
                    {
                        var sourceMessage = queue[i];
                        var newMessage = new MessageEntity
                        {
                            Id = Guid.NewGuid(),
                            ConversationId = mergedConversation.Id,
                            Role = sourceMessage.Role,
                            Content = sourceMessage.Content,
                            Timestamp = DateTime.UtcNow,
                            TokenCount = sourceMessage.TokenCount,
                            OrderIndex = orderIndex++
                        };
                        mergedMessages.Add(newMessage);
                        mergedConversation.TotalTokens += newMessage.TokenCount;
                    }
                }
            }
        }

        mergedConversation.Messages = mergedMessages;

        // Save the merged conversation
        _context.Conversations.Add(mergedConversation);

        // Create merge tracking record
        var mergeRecord = new ConversationMergeEntity
        {
            Id = Guid.NewGuid(),
            ResultConversationId = mergedConversation.Id,
            MergedAt = DateTime.UtcNow,
            MergeStrategy = mergeStrategy
        };

        var sourceIndex = 0;
        foreach (var sourceId in conversationIds)
        {
            mergeRecord.Sources.Add(new ConversationMergeSourceEntity
            {
                Id = Guid.NewGuid(),
                MergeId = mergeRecord.Id,
                SourceConversationId = sourceId,
                OrderIndex = sourceIndex++
            });
        }

        _context.ConversationMerges.Add(mergeRecord);
        
        await _context.SaveChangesAsync();
        return mergedConversation;
    }

    public async Task<List<ConversationMergeEntity>> GetMergesAsync(Guid conversationId)
    {
        return await _context.ConversationMerges
            .Include(m => m.Sources)
                .ThenInclude(s => s.SourceConversation)
            .Where(m => m.ResultConversationId == conversationId || 
                       m.Sources.Any(s => s.SourceConversationId == conversationId))
            .OrderByDescending(m => m.MergedAt)
            .ToListAsync();
    }

    public async Task<(List<ConversationEntity> forks, List<ConversationMergeEntity> merges)> GetConversationGraphAsync(Guid conversationId)
    {
        Console.WriteLine($"GetConversationGraphAsync: Starting for conversation {conversationId}");
        
        // First get the current conversation
        var currentConversation = await _context.Conversations
            .FirstOrDefaultAsync(c => c.Id == conversationId);
            
        if (currentConversation == null)
        {
            Console.WriteLine($"GetConversationGraphAsync: Conversation {conversationId} not found!");
            return (new List<ConversationEntity>(), new List<ConversationMergeEntity>());
        }
        
        // Start with the current conversation
        var allConversations = new HashSet<Guid> { conversationId };
        var toProcess = new Queue<Guid>();
        toProcess.Enqueue(conversationId);
        
        // Process all related conversations (forks and merges)
        while (toProcess.Count > 0)
        {
            var currentId = toProcess.Dequeue();
            
            // Get parent (for forks)
            var conv = await _context.Conversations
                .FirstOrDefaultAsync(c => c.Id == currentId);
            if (conv?.ParentConversationId != null && allConversations.Add(conv.ParentConversationId.Value))
            {
                toProcess.Enqueue(conv.ParentConversationId.Value);
                Console.WriteLine($"GetConversationGraphAsync: Added parent {conv.ParentConversationId.Value} of {currentId}");
            }
            
            // Get children (for forks)
            var children = await _context.Conversations
                .Where(c => c.ParentConversationId == currentId)
                .Select(c => c.Id)
                .ToListAsync();
            
            foreach (var childId in children)
            {
                if (allConversations.Add(childId))
                {
                    toProcess.Enqueue(childId);
                    Console.WriteLine($"GetConversationGraphAsync: Added child {childId} of {currentId}");
                }
            }
            
            // Get merge sources (conversations that were merged to create this one)
            var mergeAsSources = await _context.ConversationMerges
                .Include(m => m.Sources)
                .Where(m => m.ResultConversationId == currentId)
                .SelectMany(m => m.Sources.Select(s => s.SourceConversationId))
                .ToListAsync();
            
            foreach (var sourceId in mergeAsSources)
            {
                if (allConversations.Add(sourceId))
                {
                    toProcess.Enqueue(sourceId);
                    Console.WriteLine($"GetConversationGraphAsync: Added merge source {sourceId} of {currentId}");
                }
            }
            
            // Get merge results (conversations created from merging this one)
            var mergeResults = await _context.ConversationMerges
                .Include(m => m.Sources)
                .Where(m => m.Sources.Any(s => s.SourceConversationId == currentId))
                .Select(m => m.ResultConversationId)
                .ToListAsync();
            
            foreach (var resultId in mergeResults)
            {
                if (allConversations.Add(resultId))
                {
                    toProcess.Enqueue(resultId);
                    Console.WriteLine($"GetConversationGraphAsync: Added merge result {resultId} from {currentId}");
                }
            }
        }
        
        // Load all the conversation entities
        var conversations = await _context.Conversations
            .Where(c => allConversations.Contains(c.Id))
            .ToListAsync();
        
        Console.WriteLine($"GetConversationGraphAsync: Loaded {conversations.Count} conversations");
        
        // Load all related merges
        var merges = await _context.ConversationMerges
            .Include(m => m.Sources)
                .ThenInclude(s => s.SourceConversation)
            .Where(m => allConversations.Contains(m.ResultConversationId) ||
                       m.Sources.Any(s => allConversations.Contains(s.SourceConversationId)))
            .ToListAsync();

        Console.WriteLine($"GetConversationGraphAsync: Found {merges.Count} merge records");
        foreach (var merge in merges)
        {
            Console.WriteLine($"  Merge: Result={merge.ResultConversationId}, Sources=[{string.Join(", ", merge.Sources.Select(s => s.SourceConversationId))}]");
        }

        Console.WriteLine($"GetConversationGraphAsync: Returning {conversations.Count} conversations and {merges.Count} merges");
        return (conversations, merges);
    }
}