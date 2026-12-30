namespace Rowles.Morphogenesis.Experiments.Tool.Playback;

/// <summary>Playback position and speed. It has no terminal or simulation dependency.</summary>
internal sealed class PlaybackState
{
    private const double BaseFramesPerSecond = 10;
    private static readonly double[] _speeds = [0.25, 0.5, 1, 2, 4, 8];
    private int _speedIndex = 2;
    private double _pendingFrames;

    public int Position { get; private set; }

    public bool IsPlaying { get; private set; } = true;

    public double Speed => _speeds[_speedIndex];

    /// <summary>Moves playback on by the elapsed time and never passes the last simulated frame.</summary>
    public void Advance(TimeSpan elapsed, int readyCount, int frameCount)
    {
        if (!IsPlaying || readyCount == 0)
        {
            return;
        }

        _pendingFrames += elapsed.TotalSeconds * BaseFramesPerSecond * Speed;
        int whole = (int)_pendingFrames;
        _pendingFrames -= whole;
        Position = Math.Min(Position + whole, readyCount - 1);
        if (Position == frameCount - 1)
        {
            IsPlaying = false;
            _pendingFrames = 0;
        }
    }

    /// <summary>Pauses, resumes, or restarts from the beginning when playback has finished.</summary>
    public void Toggle(int frameCount)
    {
        if (!IsPlaying && Position == frameCount - 1)
        {
            Position = 0;
        }

        IsPlaying = !IsPlaying;
        _pendingFrames = 0;
    }

    public void Seek(int position, int readyCount)
    {
        IsPlaying = false;
        _pendingFrames = 0;
        Position = Math.Clamp(position, 0, Math.Max(0, readyCount - 1));
    }

    public void ChangeSpeed(int direction) =>
        _speedIndex = Math.Clamp(_speedIndex + direction, 0, _speeds.Length - 1);

    public void Restart()
    {
        Position = 0;
        IsPlaying = true;
        _pendingFrames = 0;
    }
}
