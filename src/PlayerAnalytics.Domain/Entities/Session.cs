namespace PlayerAnalytics.Domain.Entities;

public class Session
{
    public Guid Id { get; set; }
    public Guid PlayerId { get; set; }
    public string GameId { get; set; } = string.Empty;
    public DateTime StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public SessionStatus Status { get; set; }

    public double TotalWagered { get; set; }
    public double TotalWon { get; set; }
    public double NetResult => TotalWon - TotalWagered;
    public int SpinCount { get; set; }

    public TimeSpan? Duration => EndedAt.HasValue ? EndedAt - StartedAt : null;

    public Player Player { get; set; } = null!;
    public ICollection<SpinEvent> SpinEvents { get; set; } = new List<SpinEvent>();
}
