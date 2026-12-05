namespace Sixel.Core.Encoding;

/// <summary>
/// Кодирование потока данных Sixel с RLE: <c>!N&lt;char&gt;</c> для повторов от 4 штук.
/// </summary>
internal sealed class SixelRunWriter
{
    private readonly SixelStreamWriter _writer;
    private byte _lastChar;
    private int _count;

    public SixelRunWriter(SixelStreamWriter writer)
    {
        _writer = writer;
    }

    public void Add(byte value, int count = 1)
    {
        if (count <= 0)
        {
            return;
        }

        if (_count > 0 && value == _lastChar)
        {
            _count += count;
            return;
        }

        FlushRun();
        _lastChar = value;
        _count = count;
    }

    public void Flush()
    {
        FlushRun();
        _count = 0;
    }

    private void FlushRun()
    {
        if (_count == 0)
        {
            return;
        }

        if (_count >= 4)
        {
            _writer.WriteByte((byte)'!');
            _writer.WriteInt(_count);
            _writer.WriteByte(_lastChar);
        }
        else
        {
            for (var i = 0; i < _count; i++)
            {
                _writer.WriteByte(_lastChar);
            }
        }

        _count = 0;
    }
}
