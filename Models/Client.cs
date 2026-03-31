namespace task.Models;

public class Client
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string Address { get; set; }
    public string? PostCode { get; set; }
}
