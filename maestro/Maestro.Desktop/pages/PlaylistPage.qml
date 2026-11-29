import QtQuick
import QtQuick.Controls.Basic
import QtQuick.Layouts
import Amplify
import components

Item {
    id: root

    required property var search

    readonly property int searchDebounceMs: 300

    Timer {
        id: searchDebounce
        interval: root.searchDebounceMs
        onTriggered: root.search.search(searchField.text)
    }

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

        TextField {
            id: searchField
            placeholderText: qsTr("Search Spotify for songs or artists")
            Layout.fillWidth: true
            onTextChanged: searchDebounce.restart()
        }

        Label {
            visible: !root.search.isSpotifyConnected
            text: qsTr("Showing sample results until Spotify is connected.")
            color: Theme.colors.textSubtle
            font.pixelSize: Theme.fontSize.small
        }

        Label {
            visible: text !== ""
            text: root.search.isSearching ? qsTr("Searching…")
                : searchField.text.trim() !== "" && !searchDebounce.running && results.count === 0 ? qsTr("No results")
                : ""
            color: Theme.colors.textSubtle
            font.pixelSize: Theme.fontSize.normal
        }

        ListView {
            id: results
            clip: true
            spacing: 2
            model: root.search.results
            Layout.fillWidth: true
            Layout.fillHeight: true

            delegate: TrackRow {
                required property var item

                width: ListView.view.width
                title: item.title
                artist: item.artist
                album: item.album
                duration: item.duration
                artSource: item.artUrl
            }
        }
    }
}
