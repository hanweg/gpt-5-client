using System;
using ChatGPT5Client.Data.Entities;

namespace ChatGPT5Client.Data.Repositories;

public interface IPromptTemplateRepository
{
    Task<List<PromptTemplateEntity>> GetAllAsync();
    Task<PromptTemplateEntity?> GetByIdAsync(Guid id);
    Task<PromptTemplateEntity?> GetDefaultAsync();
    Task<List<PromptTemplateEntity>> GetByCategoryAsync(string category);
    Task<PromptTemplateEntity> CreateAsync(PromptTemplateEntity template);
    Task<PromptTemplateEntity> UpdateAsync(PromptTemplateEntity template);
    Task DeleteAsync(Guid id);
}