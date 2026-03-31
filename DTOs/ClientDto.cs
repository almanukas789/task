namespace task.DTOs;

public class ClientDto
{
    public required string Name { get; set; }
    public required string Address { get; set; }
    public string? PostCode { get; set; }
}
