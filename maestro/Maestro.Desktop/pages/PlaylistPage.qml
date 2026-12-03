import QtQuick
import QtQuick.Controls.Basic
import QtQuick.Controls.impl
import QtQuick.Layouts
import Amplify
import components

Item {
    id: root

    required property var search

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
            Layout.fillWidth: true
        }

        ListView {
            clip: true
            Layout.fillWidth: true
            Layout.fillHeight: true

            model: ListModel {
                ListElement { title: "Night Drive"; artist: "Kelora"; duration: "3:24" }
                ListElement { title: "Analog Sunrise"; artist: "Fieldtone"; duration: "4:02" }
                ListElement { title: "Static Bloom"; artist: "Voss & Rai"; duration: "2:57" }
                ListElement { title: "Low Tide"; artist: "Marren"; duration: "3:41" }
                ListElement { title: "Glass Room"; artist: "Kelora"; duration: "3:15" }
            }

            delegate: TrackRow {
                required title
                required artist
                required duration

                width: ListView.view.width
                leading: IconImage {
                    source: Icons.drag
                    color: Theme.colors.textSubtle
                    sourceSize.width: Theme.size.icon
                    sourceSize.height: Theme.size.icon
                }

                AmplifyButton {
                    variant: AmplifyButton.Variant.Ghost
                    display: AbstractButton.IconOnly
                    text: qsTr("Remove")
                    icon.source: Icons.close
                    implicitWidth: Theme.size.compactControlHeight
                    implicitHeight: Theme.size.compactControlHeight
                    radius: Theme.radius.small
                }
            }
        }
    }
}
