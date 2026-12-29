// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Windows.Win32.Foundation;

namespace Windows.Win32.System.Com.Tests;

public class ComManagedStreamTests
{
    [Fact]
    public void Ctor_NonSeekableStream_WrapsWithSeekableStreamAtPositionZero()
    {
        using TestStream nonSeekableStream = new(canSeek: false, numBytes: 4);
        ComManagedStream comManagedStream = new(nonSeekableStream, makeSeekable: true);
        comManagedStream.GetDataStream().CanSeek.Should().Be(true);
        comManagedStream.GetDataStream().Position.Should().Be(0);
    }

    [Fact]
    public void Ctor_SeekableStream_UsesOriginalStream()
    {
        using TestStream seekableStream = new(canSeek: true, numBytes: 4);
        ComManagedStream comManagedStream = new(seekableStream, makeSeekable: true);
        comManagedStream.GetDataStream().Should().BeSameAs(seekableStream);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(5)]
    public unsafe void Read_ShortReads_ReturnsExpectedDataAndStatus(int requested)
    {
        byte[] data = [1, 2, 3, 4];
        using ShortReadStream stream = new(data);
        IStream.Interface adapter = new ComManagedStream(stream);
        // A zero-byte request still needs a non-null destination.
        byte[] buffer = new byte[Math.Max(requested, 1)];
        int expectedRead = Math.Min(requested, data.Length);
        uint bytesRead = uint.MaxValue;

        HRESULT result;
        fixed (byte* destination = buffer)
        {
            result = adapter.Read(destination, (uint)requested, &bytesRead);
        }

        result.Should().Be(requested <= data.Length ? HRESULT.S_OK : HRESULT.S_FALSE);
        bytesRead.Should().Be((uint)expectedRead);
        buffer.Take(expectedRead).Should().Equal(data.Take(expectedRead));
        stream.Position.Should().Be(expectedRead);

        stream.Position = stream.Length;
        byte value = 0;
        bytesRead = uint.MaxValue;
        adapter.Read(&value, 1, &bytesRead).Should().Be(HRESULT.S_FALSE);
        bytesRead.Should().Be(0);
    }

    /// <summary>
    ///  Simulates a fragmented stream by returning at most one byte per read.
    /// </summary>
    private sealed class ShortReadStream(byte[] data) : MemoryStream(data)
    {
        public override int Read(byte[] buffer, int offset, int count)
            => base.Read(buffer, offset, Math.Min(count, 1));

#if NET
        public override int Read(Span<byte> buffer)
            => base.Read(buffer[..Math.Min(buffer.Length, 1)]);
#endif
    }

    private class TestStream : MemoryStream
    {
        private readonly bool _canSeek;

        public override bool CanSeek => _canSeek;

        public TestStream(bool canSeek, int numBytes) : base(new byte[numBytes])
        {
            _canSeek = canSeek;
        }
    }
}
