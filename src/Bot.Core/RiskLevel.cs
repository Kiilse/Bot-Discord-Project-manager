namespace Bot.Core;

public enum RiskLevel
{
    // First, so that a value nobody set means "needs approval".
    Write,
    ReadOnly,
}
