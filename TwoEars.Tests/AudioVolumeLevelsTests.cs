using TwoEars.Core;

namespace TwoEars.Tests;

public sealed class AudioVolumeLevelsTests
{
    [Fact]
    public void ChangingSourceVolumeDoesNotChangeCopyVolume()
    {
        var levels = new AudioVolumeLevels();

        Assert.Equal(0.35f, levels.SetSource(0.35f));

        Assert.Equal(0.35f, levels.Source);
        Assert.Equal(1f, levels.Copy);
    }

    [Fact]
    public void ChangingCopyVolumeDoesNotChangeSourceVolume()
    {
        var levels = new AudioVolumeLevels();
        levels.SetSource(0.6f);

        Assert.Equal(0.2f, levels.SetCopy(0.2f));

        Assert.Equal(0.6f, levels.Source);
        Assert.Equal(0.2f, levels.Copy);
    }

    [Theory]
    [InlineData(-1f, 0f)]
    [InlineData(0.5f, 0.5f)]
    [InlineData(2f, 1f)]
    public void BothVolumeLevelsAreClampedToSupportedRange(float value, float expected)
    {
        var levels = new AudioVolumeLevels();

        Assert.Equal(expected, levels.SetSource(value));
        Assert.Equal(expected, levels.SetCopy(value));
    }
}
