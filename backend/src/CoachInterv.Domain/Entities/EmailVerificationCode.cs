namespace CoachInterv.Domain.Entities;

public class EmailVerificationCode
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }

    // Store the HMAC hash, never the original six-digit code.
    public string CodeHash { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime ExpiresAtUtc { get; set; }

    public DateTime? UsedAtUtc { get; set; }

    public int FailedAttempts { get; set; }

    public bool IsUsed { get; set; }
}