using task.Models;

namespace task.Repositories;

public interface IActionLogRepository
{
    Task AddAsync(ActionLog log);
    Task<List<ActionLog>> GetByClientIdAsync(int clientId);
    Task<List<ActionLog>> GetAllAsync();
}
