namespace ClaimLens.Claims.Api.Data;

public class DailyCounter
{
    public string Prefix { get; set; } = null!;
    public DateOnly Date { get; set; }
    public int LastValue { get; set; }
}
