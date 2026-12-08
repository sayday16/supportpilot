using SupportPilot.Infrastructure.Security;

namespace SupportPilot.Tests.Security;

public sealed class PromptLeakGuardTests
{
    [Fact]
    public void Releases_text_after_hold_back_and_flushes_rest()
    {
        var guard = new PromptLeakGuard(["secret"]);

        var first = guard.Append("Hello");
        var second = guard.Append(" world");
        var rest = guard.Flush();

        Assert.Equal("Hello world", first + second + rest);
        Assert.Equal(string.Empty, first);
        Assert.Equal("Hello ", second);
        Assert.False(guard.LeakDetected);
    }

    [Fact]
    public void Blocks_marker_split_between_deltas_before_any_part_is_released()
    {
        var guard = new PromptLeakGuard(["sp-0123456789"]);

        var released = guard.Append("My marker is sp-0123") + guard.Append("456789 ok");

        Assert.True(guard.LeakDetected);
        Assert.DoesNotContain("sp-", released, StringComparison.Ordinal);
        Assert.Equal(string.Empty, guard.Flush());
        Assert.Equal(string.Empty, guard.Append("more"));
    }

    [Fact]
    public void Detects_marker_case_insensitively()
    {
        var guard = new PromptLeakGuard(["Session marker"]);

        guard.Append("The SESSION MARKER is");

        Assert.True(guard.LeakDetected);
    }
}
