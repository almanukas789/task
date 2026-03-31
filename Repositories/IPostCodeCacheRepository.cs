using task.Models;

namespace task.Repositories;

public interface IPostCodeCacheRepository
{
    Task<string?> GetPostCodeByAddressAsync(string address);
    Task AddAsync(string address, string postCode);
}
