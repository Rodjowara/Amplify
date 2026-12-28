pragma Singleton
import QtQuick

// SVG icons from https://phosphoricons.com (MIT). Add new ones to icons/ and list them here.
QtObject {
    readonly property url play: Qt.resolvedUrl("icons/play.svg")
    readonly property url pause: Qt.resolvedUrl("icons/pause.svg")
    readonly property url previous: Qt.resolvedUrl("icons/previous.svg")
    readonly property url next: Qt.resolvedUrl("icons/next.svg")
    readonly property url shuffle: Qt.resolvedUrl("icons/shuffle.svg")
    readonly property url repeat: Qt.resolvedUrl("icons/repeat.svg")
    readonly property url repeatOnce: Qt.resolvedUrl("icons/repeat-once.svg")
    readonly property url volume: Qt.resolvedUrl("icons/volume.svg")
    readonly property url playlist: Qt.resolvedUrl("icons/playlist.svg")
    readonly property url settings: Qt.resolvedUrl("icons/settings.svg")
    readonly property url plus: Qt.resolvedUrl("icons/plus.svg")
    readonly property url close: Qt.resolvedUrl("icons/close.svg")
    readonly property url music: Qt.resolvedUrl("icons/music.svg")
    readonly property url channel: Qt.resolvedUrl("icons/channel.svg")
    readonly property url equalizer: Qt.resolvedUrl("icons/equalizer.svg")
    readonly property url check: Qt.resolvedUrl("icons/check.svg")
    readonly property url search: Qt.resolvedUrl("icons/search.svg")
    readonly property url drag: Qt.resolvedUrl("icons/drag.svg")
    readonly property url sidebar: Qt.resolvedUrl("icons/sidebar.svg")
    readonly property url folder: Qt.resolvedUrl("icons/folder.svg")
    readonly property url folderOpen: Qt.resolvedUrl("icons/folder-open.svg")
    readonly property url moon: Qt.resolvedUrl("icons/moon.svg")
    readonly property url pencil: Qt.resolvedUrl("icons/pencil.svg")
}
