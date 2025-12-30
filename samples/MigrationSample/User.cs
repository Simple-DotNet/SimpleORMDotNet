using SimpleORMDotNet.Attributes;

namespace MigrationSample;

public class User
{
    [PrimaryKey]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [Unique]
    public string Email { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
