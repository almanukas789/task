using Microsoft.EntityFrameworkCore;
using task.Data;
using task.Models;

namespace task.Repositories;

public class ClientRepository : IClientRepository
{
    private readonly AppDbContext _context;

    public ClientRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<Client>> GetAllAsync()
    {
        return await _context.Clients.OrderBy(c => c.Name).ToListAsync();
    }

    public async Task<Client?> GetByNameAndAddressAsync(string name, string address)
    {
        return await _context.Clients
            .FirstOrDefaultAsync(c => c.Name == name && c.Address == address);
    }

    public async Task AddRangeAsync(IEnumerable<Client> clients)
    {
        await _context.Clients.AddRangeAsync(clients);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Client client)
    {
        _context.Clients.Update(client);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> ExistsAsync(string name, string address)
    {
        return await _context.Clients
            .AnyAsync(c => c.Name == name && c.Address == address);
    }
}
