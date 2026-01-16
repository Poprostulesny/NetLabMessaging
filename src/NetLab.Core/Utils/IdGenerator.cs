namespace NetLab.Core.Utils;

public static class IdGenerator
{
    private static int _next = 1000;

    public static int NextRequestId() => Interlocked.Increment(ref _next);
}
