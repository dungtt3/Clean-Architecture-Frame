namespace Banking.Domain.Entities;

/// <summary>
/// Document-shaped aggregate persisted in MongoDB (KYC / contact information).
/// </summary>
public class CustomerProfile
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string FullName { get; set; } = default!;
    public string? PhoneNumber { get; set; }
    public Address? Address { get; set; }

    /// <summary>Flexible KYC attributes (document type, nationality, ...).</summary>
    public Dictionary<string, string> Attributes { get; set; } = new();

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class Address
{
    public string Street { get; set; } = default!;
    public string City { get; set; } = default!;
    public string Country { get; set; } = default!;
}
