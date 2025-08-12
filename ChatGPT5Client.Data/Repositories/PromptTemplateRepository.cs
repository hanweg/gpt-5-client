using System;
using Microsoft.EntityFrameworkCore;
using ChatGPT5Client.Data.Context;
using ChatGPT5Client.Data.Entities;

namespace ChatGPT5Client.Data.Repositories;

public class PromptTemplateRepository : IPromptTemplateRepository
{
    private readonly ChatDbContext _context;

    public PromptTemplateRepository(ChatDbContext context)
    {
        _context = context;
    }

    public async Task<List<PromptTemplateEntity>> GetAllAsync()
    {
        return await _context.PromptTemplates
            .OrderBy(t => t.Category)
            .ThenBy(t => t.Name)
            .ToListAsync();
    }

    public async Task<PromptTemplateEntity?> GetByIdAsync(Guid id)
    {
        return await _context.PromptTemplates.FindAsync(id);
    }

    public async Task<PromptTemplateEntity?> GetDefaultAsync()
    {
        return await _context.PromptTemplates
            .FirstOrDefaultAsync(t => t.IsDefault);
    }

    public async Task<List<PromptTemplateEntity>> GetByCategoryAsync(string category)
    {
        return await _context.PromptTemplates
            .Where(t => t.Category == category)
            .OrderBy(t => t.Name)
            .ToListAsync();
    }

    public async Task<PromptTemplateEntity> CreateAsync(PromptTemplateEntity template)
    {
        template.Id = Guid.NewGuid();
        template.CreatedAt = DateTime.UtcNow;
        template.UpdatedAt = DateTime.UtcNow;
        template.IsBuiltIn = false;

        _context.PromptTemplates.Add(template);
        await _context.SaveChangesAsync();
        
        return template;
    }

    public async Task<PromptTemplateEntity> UpdateAsync(PromptTemplateEntity template)
    {
        if (template.IsBuiltIn)
            throw new InvalidOperationException("Cannot modify built-in templates");

        template.UpdatedAt = DateTime.UtcNow;
        _context.PromptTemplates.Update(template);
        await _context.SaveChangesAsync();
        
        return template;
    }

    public async Task DeleteAsync(Guid id)
    {
        var template = await _context.PromptTemplates.FindAsync(id);
        if (template != null)
        {
            if (template.IsBuiltIn)
                throw new InvalidOperationException("Cannot delete built-in templates");

            _context.PromptTemplates.Remove(template);
            await _context.SaveChangesAsync();
        }
    }
}