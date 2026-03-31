using task.Models;

namespace task.Services;

public interface IClientService
{
    Task<int> ImportClientsAsync(Stream fileStream);
    Task<int> UpdatePostCodesAsync();
    Task<List<Client>> GetAllClientsAsync();
}
