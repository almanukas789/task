namespace task.Gateway;

public interface IPostItGateway
{
    Task<string?> GetPostCodeAsync(string address);
}
