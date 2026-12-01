using System.ComponentModel.DataAnnotations;

public sealed class LicenceDetailsDto
{
    [Required, StringLength(50)] public string LicenceNumber { get; set; } = string.Empty;
    [Required, StringLength(20)] public string LicenceClass { get; set; } = string.Empty;
    [Required] public DateOnly LicenceExpiry { get; set; }
}

public sealed class LicenceReviewDto
{
    public bool Approved { get; set; }
    [StringLength(500)] public string? Note { get; set; }
}

public sealed class ProfileUpdateDto
{
    [Required, StringLength(50, MinimumLength = 2)] public string FirstName { get; set; } = string.Empty;
    [Required, StringLength(50, MinimumLength = 2)] public string LastName { get; set; } = string.Empty;
    [Required, EmailAddress, StringLength(100)] public string Email { get; set; } = string.Empty;
    [Required, RegularExpression(@"^\d{6}-\d{2}-\d{4}$")] public string Nric { get; set; } = string.Empty;
    [Required, StringLength(200, MinimumLength = 10)] public string Address { get; set; } = string.Empty;
    [Required] public string PhoneNumber { get; set; } = string.Empty;
}

public sealed class ChangePasswordDto
{
    [Required] public string CurrentPassword { get; set; } = string.Empty;
    [Required, StringLength(100, MinimumLength = 8)] public string NewPassword { get; set; } = string.Empty;
}

public sealed record UserProfileDto(int Id, string? FirstName, string? LastName, DateTime DateOfBirth,
    string? Nric, string? Email, string? Address, string? PhoneNumber, string? LicenceNumber,
    string? LicenceClass, DateOnly? LicenceExpiry, bool LicenceVerified);
