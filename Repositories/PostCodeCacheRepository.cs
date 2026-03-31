using Microsoft.EntityFrameworkCore;
using task.Data;
using task.Models;

namespace task.Repositories;

public class PostCodeCacheRepository : IPostCodeCacheRepository
{
    private readonly AppDbContext _context;

    public PostCodeCacheRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<string?> GetPostCodeByAddressAsync(string address)
    {
        var cache = await _context.PostCodeCaches
            .FirstOrDefaultAsync(c => c.Address == address);
        
        return cache?.PostCode;
    }

    public async Task AddAsync(string address, string postCode)
    {
        var exists = await _context.PostCodeCaches
            .AnyAsync(c => c.Address == address);

        if (!exists)
        {
            await _context.PostCodeCaches.AddAsync(new PostCodeCache
            {
                Address = address,
                PostCode = postCode,
                CreatedAt = DateTime.Now
            });
            await _context.SaveChangesAsync();
        }
    }
}
