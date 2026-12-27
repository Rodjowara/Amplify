import QtQuick
import QtQuick.Controls.Basic
import QtQuick.Layouts
import Amplify
import components
import pages

ApplicationWindow {
    id: win
    visible: true
    title: "Maestro"
    width: 1100; height: 700
    minimumWidth: 640; minimumHeight: 480
    color: Theme.colors.background

    // Colors for plain Qt controls (TextField, ToolTip...) that don't use the Theme directly.
    palette {
        window: Theme.colors.background
        windowText: Theme.colors.text
        base: Theme.colors.surfaceHover
        text: Theme.colors.text
        button: Theme.colors.surfaceHover
        buttonText: Theme.colors.text
        highlight: Theme.colors.primary
        placeholderText: Theme.colors.textSubtle
        toolTipBase: Theme.colors.surfaceHover
        toolTipText: Theme.colors.text
    }

    QtSynchronizationContext {
        function executeLate() { execute() }
        onPendingChanged: Qt.callLater(executeLate)
    }

    PlaybackViewModel {
        id: playback
    }

    SidebarViewModel {
        id: nav
    }

    ErrorViewModel {
        id: errorModel
    }

    SearchViewModel {
        id: searchModel
    }

    PlaylistViewModel {
        id: playlist
    }

    SettingsViewModel {
        id: settings
    }

    ImportViewModel {
        id: importer
    }

    ColumnLayout {
        anchors.fill: parent
        spacing: 0

        RowLayout {
            spacing: 0
            Layout.fillWidth: true
            Layout.fillHeight: true

            Sidebar {
                vm: nav
                Layout.fillHeight: true
                onAddAmpRequested: addAmpDialog.open()
            }

            // One page per nav.currentPage
            StackLayout {
                currentIndex: ["playlist", "settings", "tuning", "debug"].indexOf(nav.currentPage)
                Layout.fillWidth: true
                Layout.fillHeight: true

                PlaylistPage {
                    search: searchModel
                    playlist: playlist
                    playback: playback
                }
                SettingsPage {
                    settings: settings
                }
                Loader {
                    active: !!nav.selectedAmp
                    sourceComponent: AmpPage {
                        amp: nav.selectedAmp
                        onRemoveRequested: nav.removeAmp(nav.selectedAmpIp)
                    }
                }
                DebugPage {
                    playlist: playlist
                }
            }
        }

        PlaybackDock {
            id: dock
            title: playback.trackTitle
            repeat: playback.repeat
            repeatOne: playback.repeatOne
            playing: playback.playing
            position: playback.position
            duration: playback.duration
            Layout.fillWidth: true
            onPlayPauseClicked: playback.togglePlaying()
            onPreviousClicked: playback.previous()
            onNextClicked: playback.next()
            onSeekRequested: seconds => playback.seek(seconds)
            onVolumeChangeRequested: value => playback.setVolume(value)
            onShuffleToggled: on => playback.setShuffle(on)
            onRepeatClicked: playback.cycleRepeat()
        }

        Timer {
            interval: 500
            repeat: true
            running: playback.playing && !dock.seeking
            onTriggered: playback.updatePosition()
        }
    }

    FileDropArea {
        anchors.fill: parent
        onDropped: drop => {
            for (const url of drop.urls)
                importer.importFile(url.toString())
            drop.accept(Qt.CopyAction)
        }
    }

    AddAmpDialog {
        id: addAmpDialog
        vm: nav
    }

    ErrorView {
        errors: errorModel
        bannerBottomMargin: dock.height
        anchors.fill: parent
    }
}
