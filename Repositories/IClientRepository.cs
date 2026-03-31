using task.Models;

namespace task.Repositories;

public interface IClientRepository
{
    Task<List<Client>> GetAllAsync();
    Task<Client?> GetByNameAndAddressAsync(string name, string address);
    Task AddRangeAsync(IEnumerable<Client> clients);
    Task UpdateAsync(Client client);
    Task<bool> ExistsAsync(string name, string address);
}
