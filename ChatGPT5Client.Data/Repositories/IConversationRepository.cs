using System;
using ChatGPT5Client.Data.Entities;

namespace ChatGPT5Client.Data.Repositories;

public interface IConversationRepository
{
    Task<ConversationEntity?> GetByIdAsync(Guid id, bool includeMessages = false);
    Task<List<ConversationEntity>> GetAllAsync(int limit = 100);
    Task<List<ConversationEntity>> GetRecentAsync(int count = 20);
    Task<ConversationEntity> CreateAsync(ConversationEntity conversation);
    Task<ConversationEntity> UpdateAsync(ConversationEntity conversation);
    Task DeleteAsync(Guid id);
    Task<List<ConversationEntity>> SearchAsync(string searchTerm);
    Task<ConversationEntity> ForkAsync(Guid conversationId, Guid? atMessageId = null);
    Task<List<ConversationEntity>> GetForksAsync(Guid parentId);
    Task<ConversationEntity> MergeAsync(List<Guid> conversationIds, string mergeStrategy = "chronological");
    Task<List<ConversationMergeEntity>> GetMergesAsync(Guid conversationId);
    Task<(List<ConversationEntity> forks, List<ConversationMergeEntity> merges)> GetConversationGraphAsync(Guid conversationId);
}