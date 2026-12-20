namespace BOCCHI.Modules.Automator;

internal sealed class RetargetGate
{
    private long nextAttempt;
    private int failures;
    public int Attempts { get; private set; }

    public bool Ready(long now, bool busy)
    {
        return !busy && failures < 3 && now >= nextAttempt;
    }

    public void Record(long now, bool accepted)
    {
        Attempts++;
        failures = accepted ? 0 : failures + 1;
        nextAttempt = now + (accepted ? 350 : 750);
    }
}
