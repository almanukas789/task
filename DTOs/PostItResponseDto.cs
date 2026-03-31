namespace task.DTOs;

public class PostItResponseDto
{
    public string? Status { get; set; }
    public bool Success { get; set; }
    public string? Message { get; set; }
    public int MessageCode { get; set; }
    public int Total { get; set; }
    public List<PostItDataDto>? Data { get; set; }
}

public class PostItDataDto
{
    public string? PostCode { get; set; }
}
