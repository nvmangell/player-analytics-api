namespace PlayerAnalytics.Domain.Entities;

public class SpinEvent
{
    public Guid Id { get; set; }
    public Guid SessionId { get; set; }
    public DateTime OccurredAt { get; set; }
    public double BetAmount { get; set; }
    public double WinAmount { get; set; }
    public bool IsBonusTrigger { get; set; }

    public Session Session { get; set; } = null!;
}
