using SimpleORMDotNet.Attributes;

namespace ComplexTransactions;

public class Account
{
    [PrimaryKey]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public decimal Balance { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
