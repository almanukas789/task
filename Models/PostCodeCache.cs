namespace task.Models;

public class PostCodeCache
{
    public int Id { get; set; }
    public required string Address { get; set; }
    public required string PostCode { get; set; }
    public DateTime CreatedAt { get; set; }
}
