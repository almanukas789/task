namespace task.Models;

public class ActionLog
{
    public int Id { get; set; }
    public int? ClientId { get; set; }
    public required string Action { get; set; }
    public string? Details { get; set; }
    public DateTime CreatedAt { get; set; }
    
    public Client? Client { get; set; }
}
