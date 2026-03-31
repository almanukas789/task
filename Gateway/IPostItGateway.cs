using task.DTOs;

namespace task.Gateway;

public interface IPostItGateway
{
    Task<PostItResponseDto?> GetPostCodeAsync(string address);
}
