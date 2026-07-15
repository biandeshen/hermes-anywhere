namespace HermesAnywhere.Models;

public sealed record DiagnosticCheck(string Name, DiagnosticLevel Level, string Detail);

public enum DiagnosticLevel { Pass, Warning, Fail }

public sealed class DiagnosticReport
{
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.Now;
    public List<DiagnosticCheck> Checks { get; init; } = [];
    public bool IsHealthy => Checks.All(check => check.Level != DiagnosticLevel.Fail);

    public override string ToString()
    {
        var lines = new List<string>
        {
            "Hermes Anywhere portability report",
            $"Created: {CreatedAt:yyyy-MM-dd HH:mm:ss zzz}",
            $"Result: {(IsHealthy ? "READY" : "ACTION REQUIRED")}",
            ""
        };
        lines.AddRange(Checks.Select(check => $"[{check.Level.ToString().ToUpperInvariant()}] {check.Name}: {check.Detail}"));
        return string.Join(Environment.NewLine, lines);
    }
}
