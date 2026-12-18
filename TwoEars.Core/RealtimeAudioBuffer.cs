using NAudio.Wave;

namespace TwoEars.Core;

/// <summary>
/// A bounded, thread-safe audio queue that favors fresh audio over stale queued audio.
/// </summary>
internal sealed class RealtimeAudioBuffer : IWaveProvider
{
    private readonly object _gate = new();
    private readonly byte[] _buffer;
    private readonly int _blockAlign;
    private int _readPosition;
    private int _writePosition;
    private int _bufferedBytes;

    public RealtimeAudioBuffer(WaveFormat waveFormat, TimeSpan capacity)
    {
        ArgumentNullException.ThrowIfNull(waveFormat);
        if (capacity <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(capacity));

        WaveFormat = waveFormat;
        _blockAlign = waveFormat.BlockAlign;
        var requestedLength = (int)Math.Ceiling(capacity.TotalSeconds * waveFormat.AverageBytesPerSecond);
        var alignedLength = requestedLength - requestedLength % _blockAlign;
        _buffer = new byte[Math.Max(_blockAlign, alignedLength)];
    }

    public WaveFormat WaveFormat { get; }

    public void AddSamples(byte[] source, int offset, int count)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (offset < 0 || count < 0 || offset > source.Length - count)
            throw new ArgumentOutOfRangeException(nameof(count));

        count -= count % _blockAlign;
        if (count == 0)
            return;

        if (count > _buffer.Length)
        {
            var excess = count - _buffer.Length;
            offset += excess;
            count = _buffer.Length;
        }

        lock (_gate)
        {
            var overflow = Math.Max(0, count - (_buffer.Length - _bufferedBytes));
            if (overflow > 0)
            {
                _readPosition = (_readPosition + overflow) % _buffer.Length;
                _bufferedBytes -= overflow;
            }

            CopyIntoRing(source, offset, count);
            _bufferedBytes += count;
        }
    }

    public int Read(byte[] destination, int offset, int count)
    {
        ArgumentNullException.ThrowIfNull(destination);
        if (offset < 0 || count < 0 || offset > destination.Length - count)
            throw new ArgumentOutOfRangeException(nameof(count));

        lock (_gate)
        {
            var bytesToRead = Math.Min(count, _bufferedBytes);
            bytesToRead -= bytesToRead % _blockAlign;
            CopyFromRing(destination, offset, bytesToRead);
            _bufferedBytes -= bytesToRead;
            Array.Clear(destination, offset + bytesToRead, count - bytesToRead);
            return count;
        }
    }

    private void CopyIntoRing(byte[] source, int offset, int count)
    {
        var firstPart = Math.Min(count, _buffer.Length - _writePosition);
        Buffer.BlockCopy(source, offset, _buffer, _writePosition, firstPart);
        var secondPart = count - firstPart;
        if (secondPart > 0)
            Buffer.BlockCopy(source, offset + firstPart, _buffer, 0, secondPart);
        _writePosition = (_writePosition + count) % _buffer.Length;
    }

    private void CopyFromRing(byte[] destination, int offset, int count)
    {
        var firstPart = Math.Min(count, _buffer.Length - _readPosition);
        Buffer.BlockCopy(_buffer, _readPosition, destination, offset, firstPart);
        var secondPart = count - firstPart;
        if (secondPart > 0)
            Buffer.BlockCopy(_buffer, 0, destination, offset + firstPart, secondPart);
        _readPosition = (_readPosition + count) % _buffer.Length;
    }
}
