using SimpleORMDotNet.Attributes;

namespace WebApiWithDI;

public class Todo
{
    [PrimaryKey]
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    public bool IsCompleted { get; set; }

    public DateTime CreatedAt { get; set; }
}
