using Xunit;
using Rowles.Morphogenesis.Experiments.Tool.Playback;

namespace Rowles.Morphogenesis.Experiments.Tests;

public sealed class PlaybackStateTests
{
    [Fact]
    public void AdvancesTenFramesPerSecondAndCarriesFractions()
    {
        PlaybackState playback = new();
        playback.Advance(TimeSpan.FromMilliseconds(150), 100, 100);
        Assert.Equal(1, playback.Position);
        playback.Advance(TimeSpan.FromMilliseconds(50), 100, 100);
        Assert.Equal(2, playback.Position);
    }

    [Fact]
    public void WaitsForTheSimulationWithoutStopping()
    {
        PlaybackState playback = new();
        playback.Advance(TimeSpan.FromSeconds(5), 4, 100);
        Assert.Equal(3, playback.Position);
        Assert.True(playback.IsPlaying);
    }

    [Fact]
    public void StopsAtTheEndAndToggleStartsAgain()
    {
        PlaybackState playback = new();
        playback.Advance(TimeSpan.FromSeconds(60), 20, 20);
        Assert.Equal(19, playback.Position);
        Assert.False(playback.IsPlaying);

        playback.Toggle(20);
        Assert.Equal(0, playback.Position);
        Assert.True(playback.IsPlaying);
    }

    [Fact]
    public void SeekPausesAndClamps()
    {
        PlaybackState playback = new();
        playback.Seek(500, 10);
        Assert.Equal(9, playback.Position);
        Assert.False(playback.IsPlaying);
        playback.Seek(-3, 10);
        Assert.Equal(0, playback.Position);
    }

    [Fact]
    public void SpeedStaysWithinItsRange()
    {
        PlaybackState playback = new();
        for (int press = 0; press < 20; press++)
        {
            playback.ChangeSpeed(1);
        }

        Assert.Equal(8, playback.Speed);
        for (int press = 0; press < 20; press++)
        {
            playback.ChangeSpeed(-1);
        }

        Assert.Equal(0.25, playback.Speed);
    }
}
