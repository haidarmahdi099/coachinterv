namespace CoachInterv.Domain.Entities;

public class PasswordResetCode
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }

    // Store only the HMAC hash, never the original code.
    public string CodeHash { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime ExpiresAtUtc { get; set; }

    public DateTime? UsedAtUtc { get; set; }

    public int FailedAttempts { get; set; }

    public bool IsUsed => UsedAtUtc.HasValue;
}