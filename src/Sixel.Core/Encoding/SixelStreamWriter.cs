using Sixel.Core.Rendering;

namespace Sixel.Core.Encoding;

/// <summary>
/// Потоковый писатель Sixel-байтов. Работает только с "Stream" и
/// байтами: никаких "TextWriter" и перекодирования строк.
/// </summary>
internal sealed class SixelStreamWriter : IDisposable
{
    private const int DefaultBufferSize = 64 * 1024;

    private readonly Stream _stream;
    private byte[]? _buffer;
    private int _position;

    public SixelStreamWriter(Stream stream)
    {
        _stream = stream ?? throw new ArgumentNullException(nameof(stream));
        _buffer = System.Buffers.ArrayPool<byte>.Shared.Rent(DefaultBufferSize);
    }

    public void WriteByte(byte value)
    {
        var buffer = _buffer ?? throw new ObjectDisposedException(nameof(SixelStreamWriter));
        if (_position == buffer.Length)
        {
            FlushBuffer();
        }

        buffer[_position++] = value;
    }

    public void WriteInt(int value)
    {
        if (value == 0)
        {
            WriteByte((byte)'0');
            return;
        }

        Span<byte> digits = stackalloc byte[10];
        var count = 0;
        while (value > 0)
        {
            digits[count++] = (byte)('0' + (value % 10));
            value /= 10;
        }

        while (count > 0)
        {
            WriteByte(digits[--count]);
        }
    }

    public void Flush()
    {
        FlushBuffer();
        _stream.Flush();
    }

    private void FlushBuffer()
    {
        if (_position > 0)
        {
            _stream.Write(_buffer!, 0, _position);
            _position = 0;
        }
    }

    public void Dispose()
    {
        var buffer = _buffer;
        _buffer = null;
        if (buffer is not null)
        {
            System.Buffers.ArrayPool<byte>.Shared.Return(buffer);
        }
    }
}
