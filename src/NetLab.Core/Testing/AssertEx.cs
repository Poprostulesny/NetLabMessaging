namespace NetLab.Core.Testing;

public static class AssertEx
{
    public static void True(bool condition, string message)
    {
        if (!condition) throw new Exception("ASSERT TRUE failed: " + message);
    }

    public static void Equal<T>(T expected, T actual, string message)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new Exception($"ASSERT EQUAL failed: expected={expected} actual={actual}. {message}");
        }
    }
}
