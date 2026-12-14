import QtQuick
import QtQuick.Controls.Basic
import QtQuick.Controls.impl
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

    SpotifyViewModel {
        id: spotify
    }

    SearchViewModel {
        id: searchModel
    }

    PlaylistViewModel {
        id: playlist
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
                SettingsPage { spotify: spotify }
                Loader {
                    active: !!nav.selectedAmp
                    sourceComponent: AmpPage {
                        amp: nav.selectedAmp
                        onRemoveRequested: nav.removeAmp(nav.selectedAmpIp)
                    }
                }
                DebugPage {
                    spotify: spotify
                    playlist: playlist
                }
            }
        }

        // TODO: shuffle/repeat and seek need backend support (playlist).
        PlaybackDock {
            id: dock
            title: playback.trackTitle
            playing: playback.playing
            Layout.fillWidth: true
            onPlayPauseClicked: playback.togglePlaying()
            onPreviousClicked: playback.previous()
            onNextClicked: playback.next()
            onVolumeChangeRequested: value => playback.setVolume(value)
        }
    }

    DropArea {
        id: libraryDrop
        anchors.fill: parent
        keys: ["text/uri-list"]
        onDropped: drop => {
            for (const url of drop.urls)
                searchModel.addToLibrary(url.toString())
            drop.accept(Qt.CopyAction)
        }

        Rectangle {
            anchors.fill: parent
            visible: libraryDrop.containsDrag
            color: Theme.colors.dropOverlay

            IconImage {
                anchors.centerIn: parent
                source: Icons.folderOpen
                color: Theme.colors.text
                sourceSize.width: Theme.size.largeIcon
                sourceSize.height: Theme.size.largeIcon
            }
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
