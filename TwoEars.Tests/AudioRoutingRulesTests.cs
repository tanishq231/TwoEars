using TwoEars.Core;

namespace TwoEars.Tests;

public sealed class AudioRoutingRulesTests
{
    [Theory]
    [InlineData(null, "copy")]
    [InlineData("source", null)]
    [InlineData(" ", "copy")]
    [InlineData("source", "")]
    [InlineData("same", "same")]
    [InlineData("Device-A", "device-a")]
    public void StartRequiresTwoNonblankDistinctDeviceIds(string? sourceId, string? copyId)
    {
        Assert.False(AudioRoutingRules.IsValidDevicePair(sourceId, copyId));
        Assert.Throws<ArgumentException>(() => AudioRoutingRules.ValidateDevicePair(sourceId, copyId));
    }

    [Fact]
    public void StartAllowsTwoDifferentDeviceIds()
    {
        Assert.True(AudioRoutingRules.IsValidDevicePair("source", "copy"));
        AudioRoutingRules.ValidateDevicePair("source", "copy");
    }
}
