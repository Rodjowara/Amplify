using System.Buffers.Binary;
using System.Text;
using System.Text.Json;

namespace Maestro.Core.Services.Snapcast;

public enum SnapMessageType : ushort
{
    CodecHeader = 1,
    WireChunk = 2,
    ServerSettings = 3,
    Time = 4,
    Hello = 5,
    ClientInfo = 7,
}

public readonly record struct SnapHeader(
    SnapMessageType Type,
    ushort Id,
    ushort RefersTo,
    long SentMicroseconds,
    long ReceivedMicroseconds,
    uint PayloadSize);

public sealed record SnapHello(string ID, string HostName, string ClientName);

public sealed record SnapClientInfo(int Volume, bool Muted);

public sealed record SnapServerSettings(int BufferMs, int Latency, bool Muted, int Volume);

/// <summary>Snapcast binary protocol (doc/binary_protocol.md), little-endian.</summary>
public static class SnapMessages
{
    public const int HeaderSize = 26;

    private const int IdOffset = 2;
    private const int RefersToOffset = 4;
    private const int SentOffset = 6;
    private const int ReceivedOffset = 14;
    private const int SizeOffset = 22;
    private const int TimevalSize = 8;
    private const int LengthPrefixSize = 4;
    private const int MicrosecondsPerSecond = 1_000_000;

    private const int WaveHeaderSize = 44;
    private const int WaveFormatChunkSize = 16;
    private const ushort WavePcmFormat = 1;
    private const int BitsPerByte = 8;
    private const string PcmCodec = "pcm";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static SnapHeader ReadHeader(ReadOnlySpan<byte> header, long receivedMicroseconds) => new(
        (SnapMessageType)BinaryPrimitives.ReadUInt16LittleEndian(header),
        BinaryPrimitives.ReadUInt16LittleEndian(header[IdOffset..]),
        BinaryPrimitives.ReadUInt16LittleEndian(header[RefersToOffset..]),
        ReadTimeval(header[SentOffset..]),
        receivedMicroseconds,
        BinaryPrimitives.ReadUInt32LittleEndian(header[SizeOffset..]));

    /// <summary>Reads a length-prefixed JSON payload (Hello, ClientInfo).</summary>
    public static T ReadJson<T>(ReadOnlySpan<byte> payload)
    {
        var length = (int)BinaryPrimitives.ReadUInt32LittleEndian(payload);
        return JsonSerializer.Deserialize<T>(payload.Slice(LengthPrefixSize, length), JsonOptions)
            ?? throw new JsonException($"Empty {typeof(T).Name} payload.");
    }

    public static byte[] ServerSettings(SnapServerSettings settings)
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(settings, JsonOptions);
        var message = NewMessage(SnapMessageType.ServerSettings, LengthPrefixSize + json.Length);
        WriteLengthPrefixed(message.AsSpan(HeaderSize), json);
        return message;
    }

    public static byte[] PcmCodecHeader(int sampleRate, int bitDepth, int channels)
    {
        var codec = Encoding.ASCII.GetBytes(PcmCodec);
        var message = NewMessage(SnapMessageType.CodecHeader, LengthPrefixSize + codec.Length + LengthPrefixSize + WaveHeaderSize);
        var payload = message.AsSpan(HeaderSize);
        WriteLengthPrefixed(payload, codec);
        BinaryPrimitives.WriteUInt32LittleEndian(payload[(LengthPrefixSize + codec.Length)..], WaveHeaderSize);
        WriteWaveHeader(payload[(LengthPrefixSize + codec.Length + LengthPrefixSize)..], sampleRate, bitDepth, channels);
        return message;
    }

    public static byte[] WireChunk(long timestampMicroseconds, ReadOnlySpan<byte> pcm)
    {
        var message = NewMessage(SnapMessageType.WireChunk, TimevalSize + LengthPrefixSize + pcm.Length);
        var payload = message.AsSpan(HeaderSize);
        WriteTimeval(payload, timestampMicroseconds);
        WriteLengthPrefixed(payload[TimevalSize..], pcm);
        return message;
    }

    /// <summary>
    /// The reply's payload is the client-to-server latency. Its sent time is left at 0 and must be
    /// set with <see cref="StampSent"/> right before writing, because the client measures the
    /// server-to-client latency from it.
    /// </summary>
    public static byte[] TimeReply(SnapHeader request)
    {
        var message = NewMessage(SnapMessageType.Time, TimevalSize, request.Id, request.ReceivedMicroseconds);
        WriteTimeval(message.AsSpan(HeaderSize), request.ReceivedMicroseconds - request.SentMicroseconds);
        return message;
    }

    public static bool IsTime(ReadOnlySpan<byte> message) =>
        (SnapMessageType)BinaryPrimitives.ReadUInt16LittleEndian(message) == SnapMessageType.Time;

    public static void StampSent(Span<byte> message, long sentMicroseconds) =>
        WriteTimeval(message[SentOffset..], sentMicroseconds);

    private static byte[] NewMessage(SnapMessageType type, int payloadSize, ushort refersTo = 0, long receivedMicroseconds = 0)
    {
        var message = new byte[HeaderSize + payloadSize];
        var header = message.AsSpan();
        BinaryPrimitives.WriteUInt16LittleEndian(header, (ushort)type);
        BinaryPrimitives.WriteUInt16LittleEndian(header[RefersToOffset..], refersTo);
        WriteTimeval(header[ReceivedOffset..], receivedMicroseconds);
        BinaryPrimitives.WriteUInt32LittleEndian(header[SizeOffset..], (uint)payloadSize);
        return message;
    }

    private static void WriteWaveHeader(Span<byte> header, int sampleRate, int bitDepth, int channels)
    {
        var blockAlign = channels * bitDepth / BitsPerByte;
        Encoding.ASCII.GetBytes("RIFF", header);
        BinaryPrimitives.WriteUInt32LittleEndian(header[4..], WaveHeaderSize - 8);
        Encoding.ASCII.GetBytes("WAVE", header[8..]);
        Encoding.ASCII.GetBytes("fmt ", header[12..]);
        BinaryPrimitives.WriteUInt32LittleEndian(header[16..], WaveFormatChunkSize);
        BinaryPrimitives.WriteUInt16LittleEndian(header[20..], WavePcmFormat);
        BinaryPrimitives.WriteUInt16LittleEndian(header[22..], (ushort)channels);
        BinaryPrimitives.WriteUInt32LittleEndian(header[24..], (uint)sampleRate);
        BinaryPrimitives.WriteUInt32LittleEndian(header[28..], (uint)(sampleRate * blockAlign));
        BinaryPrimitives.WriteUInt16LittleEndian(header[32..], (ushort)blockAlign);
        BinaryPrimitives.WriteUInt16LittleEndian(header[34..], (ushort)bitDepth);
        Encoding.ASCII.GetBytes("data", header[36..]);
        BinaryPrimitives.WriteUInt32LittleEndian(header[40..], 0);
    }

    private static void WriteLengthPrefixed(Span<byte> destination, ReadOnlySpan<byte> bytes)
    {
        BinaryPrimitives.WriteUInt32LittleEndian(destination, (uint)bytes.Length);
        bytes.CopyTo(destination[LengthPrefixSize..]);
    }

    private static void WriteTimeval(Span<byte> destination, long microseconds)
    {
        BinaryPrimitives.WriteInt32LittleEndian(destination, (int)(microseconds / MicrosecondsPerSecond));
        BinaryPrimitives.WriteInt32LittleEndian(destination[4..], (int)(microseconds % MicrosecondsPerSecond));
    }

    private static long ReadTimeval(ReadOnlySpan<byte> source) =>
        (long)BinaryPrimitives.ReadInt32LittleEndian(source) * MicrosecondsPerSecond
        + BinaryPrimitives.ReadInt32LittleEndian(source[4..]);
}
