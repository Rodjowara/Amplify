namespace Maestro.Core.Errors;

public enum ErrorCode
{
    Unknown,

    AMP_InvalidAddress,
    AMP_AlreadyAdded,
    AMP_EmptyName,
    AMP_NameTaken,
    AMP_Unexpected,
    AMP_Unreachable,
    AMP_Timeout,

    FileNotFound,
    FfmpegNotFound,
    StreamInterrupted,

    SNAPCAST_PortInUse,

    SPOTIFY_NotConnected,
    SPOTIFY_Unexpected,

    TRACK_AlreadyAdded,

    IMPORT_AlreadyAdded,
    IMPORT_UnsupportedFormat,
}
