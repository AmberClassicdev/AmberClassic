namespace Amberline.Tests;

/// <summary>The patch line the shared checks in host/tests run against (the other line keeps its own copy of this file).</summary>
internal static class TestLine
{
    /// <summary>Whether the 1.0.0.132 line's replay-recorded behaviour applies (the 132 line's *.Line.cs seams).</summary>
    public static bool Patch132 { get; } = false;
}
