namespace Maestro.Core.Services.Snapcast.Messages;

internal enum MessageType
{
    CodecHeader = 1,
    WireChunk = 2,
    ServerSettings = 3,
    Time = 4,
    Hello = 5,
    ClientInfo = 7,
    Error = 8
}
