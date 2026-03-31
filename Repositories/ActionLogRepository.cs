using Microsoft.EntityFrameworkCore;
using task.Data;
using task.Models;

namespace task.Repositories;

public class ActionLogRepository : IActionLogRepository
{
    private readonly AppDbContext _context;

    public ActionLogRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(ActionLog log)
    {
        await _context.ActionLogs.AddAsync(log);
        await _context.SaveChangesAsync();
    }

    public async Task<List<ActionLog>> GetByClientIdAsync(int clientId)
    {
        return await _context.ActionLogs
            .Where(l => l.ClientId == clientId)
            .OrderByDescending(l => l.CreatedAt)
            .ToListAsync();
    }

    public async Task<List<ActionLog>> GetAllAsync()
    {
        return await _context.ActionLogs
            .OrderByDescending(l => l.CreatedAt)
            .ToListAsync();
    }
}
