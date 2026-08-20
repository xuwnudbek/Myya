namespace Myya.Api.Models.Auth;

public sealed class EmailVerification
{
    public Guid Id { get; set; }
    public string Code { get; set; } = null!;
    public DateTime ExpiresAt { get; set; }
    public bool IsUsed { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
}
