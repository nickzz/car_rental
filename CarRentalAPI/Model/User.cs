
using System.ComponentModel.DataAnnotations.Schema;

public enum UserRole { Admin, Customer }

public class User
{
    public int Id { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }

    [Column(TypeName = "date")]
    public DateTime DOB { get; set; }
    
    public string? ICNumber { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? Password { get; set; }
    public string? PhoneNumber { get; set; }
    public string? LicenceNumber { get; set; }
    public string? LicenceClass { get; set; }
    public DateOnly? LicenceExpiry { get; set; }
    public bool LicenceVerified { get; set; }
    public DateTime? LicenceVerifiedAt { get; set; }
    public int? LicenceVerifiedBy { get; set; }
    public UserRole Role { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

