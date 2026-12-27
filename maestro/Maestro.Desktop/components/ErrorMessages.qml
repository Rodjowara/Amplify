pragma Singleton
import QtQuick

QtObject {
    function text(code, argument) {
        switch (code) {
        case "AMP_InvalidAddress": return qsTr("\"%1\" is not a valid amp address.").arg(argument("address"))
        case "AMP_AlreadyAdded": return qsTr("An amp with the address %1 is already added.").arg(argument("address"))
        case "AMP_EmptyName": return qsTr("Enter a name for the amp.")
        case "AMP_NameTaken": return qsTr("An amp named \"%1\" is already added.").arg(argument("name"))
        case "AMP_Unreachable": return qsTr("Can't reach amp %1. Check that it is on and in the same network.").arg(argument("amp"))
        case "AMP_Timeout": return qsTr("Amp %1 did not answer in time.").arg(argument("amp"))
        case "AMP_Unexpected": return qsTr("Amp %1 reported an error: %2").arg(argument("amp")).arg(argument("message"))
        case "FileNotFound": return qsTr("The file \"%1\" could not be found.").arg(argument("path"))
        case "FfmpegNotFound": return qsTr("ffmpeg is not installed. Install it and restart Maestro.")
        case "SNAPCAST_PortInUse": return qsTr("Port %1 is already in use. Close other snapserver apps and restart Maestro.").arg(argument("port"))
        case "StreamInterrupted": return qsTr("Playback stopped because the file could not be read.")
        case "SPOTIFY_NotConnected": return qsTr("Spotify is not connected.")
        case "SPOTIFY_Unexpected": return qsTr("Spotify reported an error: %1").arg(argument("message"))
        case "TRACK_AlreadyAdded": return qsTr("\"%1\" is already in the playlist.").arg(argument("title"))
        case "IMPORT_AlreadyAdded": return qsTr("\"%1\" is already in the music folder.").arg(argument("name"))
        case "IMPORT_UnsupportedFormat": return qsTr("\"%1\" is not a supported audio file.").arg(argument("name"))
        default: return qsTr("Something went wrong.")
        }
    }
}
