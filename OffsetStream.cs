namespace XExtractor;

/// <summary>
/// 偏移流 - 从基础流的指定偏移量开始读取
/// </summary>
public class OffsetStream : Stream
{
    private readonly Stream _baseStream;
    private readonly long _offset;
    private long _position;

    public OffsetStream(Stream baseStream, long offset)
    {
        if (!baseStream.CanRead)
        {
            throw new ArgumentException($"{nameof(baseStream)} must be readable.");
        }
        if (!baseStream.CanSeek)
        {
            throw new ArgumentException($"{nameof(baseStream)} must be seekable.");
        }
        
        _baseStream = baseStream;
        _offset = offset;
        _position = 0;
    }

    public override bool CanRead => true;
    public override bool CanSeek => true;
    public override bool CanWrite => false;
    public override bool CanTimeout => _baseStream.CanTimeout;

    public override long Length => _baseStream.Length - _offset;

    public override long Position
    {
        get => _position;
        set
        {
            if (value < 0 || value > Length)
                throw new ArgumentOutOfRangeException(nameof(value));
            _position = value;
        }
    }

    public override void Flush() => _baseStream.Flush();

    public override int Read(byte[] buffer, int offset, int count)
    {
        _baseStream.Position = _offset + _position;
        int bytesRead = _baseStream.Read(buffer, offset, count);
        _position += bytesRead;
        return bytesRead;
    }

    public override long Seek(long offset, SeekOrigin origin)
    {
        var newPosition = origin switch
        {
            SeekOrigin.Begin => offset,
            SeekOrigin.Current => _position + offset,
            SeekOrigin.End => Length + offset,
            _ => throw new ArgumentOutOfRangeException(nameof(origin)),
        };

        if (newPosition < 0 || newPosition > Length)
            throw new ArgumentOutOfRangeException(nameof(offset));

        _position = newPosition;
        return _position;
    }

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        // 不关闭基础流，由调用者负责
        base.Dispose(disposing);
    }
}
