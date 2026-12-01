public class LicenceVerificationHistory
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public int? VerifiedById { get; set; }
    public User? VerifiedBy { get; set; }
    public bool Approved { get; set; }
    public DateTime ChangedAt { get; set; }
    public string? Note { get; set; }
}
