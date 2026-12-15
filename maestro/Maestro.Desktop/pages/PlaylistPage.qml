import QtQuick
import QtQuick.Controls.Basic
import QtQuick.Controls.impl
import QtQuick.Layouts
import Amplify
import components

Item {
    id: root

    required property var search
    required property var playlist
    required property var playback

    ColumnLayout {
        anchors.fill: parent
        anchors.margins: Theme.spacing.large
        spacing: Theme.spacing.normal

        RowLayout {
            spacing: Theme.spacing.normal
            Layout.fillWidth: true

            Label {
                text: qsTr("Playlist")
                color: Theme.colors.text
                font.pixelSize: Theme.fontSize.title
            }

            Label {
                visible: root.search.isSpotifyConnected
                text: qsTr("Spotify connected")
                color: Theme.colors.primary
                font.pixelSize: Theme.fontSize.small
                padding: Theme.spacing.small
                background: Rectangle {
                    color: Theme.colors.primarySubtle
                    radius: Theme.radius.small
                }
            }

            Item {
                Layout.fillWidth: true
            }

            AmplifyButton {
                visible: !root.search.isSpotifyConnected
                text: root.search.isConnecting ? qsTr("Connecting…") : qsTr("Connect Spotify")
                enabled: !root.search.isConnecting
                horizontalPadding: Theme.spacing.large
                onClicked: root.search.connectSpotify()
            }
        }

        SearchDropdown {
            search: root.search
            playlist: root.playlist
            Layout.fillWidth: true
        }

        Item {
            visible: trackList.count === 0
            Layout.fillWidth: true
            Layout.fillHeight: true

            ColumnLayout {
                anchors.centerIn: parent
                spacing: Theme.spacing.small

                Label {
                    text: qsTr("Your playlist is empty")
                    color: Theme.colors.text
                    font.pixelSize: Theme.fontSize.large
                    Layout.alignment: Qt.AlignHCenter
                }

                Label {
                    text: qsTr("Search for a song above to add it.")
                    color: Theme.colors.textSubtle
                    font.pixelSize: Theme.fontSize.normal
                    Layout.alignment: Qt.AlignHCenter
                }
            }
        }

        ListView {
            id: trackList
            visible: count > 0
            clip: true
            Layout.fillWidth: true
            Layout.fillHeight: true

            model: root.playlist.tracks

            delegate: TrackRow {
                id: track

                required property var item

                width: ListView.view.width
                title: item.title
                artist: item.artist
                duration: item.duration
                leading: IconImage {
                    source: Icons.drag
                    color: Theme.colors.textSubtle
                    sourceSize.width: Theme.size.icon
                    sourceSize.height: Theme.size.icon
                }

                AmplifyButton {
                    variant: AmplifyButton.Variant.Ghost
                    display: AbstractButton.IconOnly
                    text: qsTr("Play")
                    onClicked: root.playback.playTrack(track.item)
                    icon.source: Icons.play
                    implicitWidth: Theme.size.compactControlHeight
                    implicitHeight: Theme.size.compactControlHeight
                    radius: Theme.radius.small
                }

                AmplifyButton {
                    variant: AmplifyButton.Variant.Ghost
                    display: AbstractButton.IconOnly
                    text: qsTr("Remove")
                    onClicked: root.playlist.remove(track.item)
                    icon.source: Icons.close
                    implicitWidth: Theme.size.compactControlHeight
                    implicitHeight: Theme.size.compactControlHeight
                    radius: Theme.radius.small
                }
            }
        }
    }
}
