import QtQuick
import QtQuick.Layouts
import Amplify
import amp_ui

Item {
    id: root

    required property var backend

    RowLayout {
        anchors.centerIn: parent
        spacing: Theme.spacing.large

        ColumnLayout {
            spacing: Theme.spacing.small
            Layout.maximumWidth: root.width / 2

            Text {
                text: qsTr("NOW PLAYING")
                color: Theme.colors.textMuted
                font.pixelSize: Theme.fontSize.normal
            }

            AmplifyTrackInfo {
                title: root.backend.trackTitle
                artist: root.backend.trackArtist
                artSource: root.backend.trackArtUrl
                artSize: Theme.size.controlHeight * 2
                titleSize: Theme.fontSize.large
                artistSize: Theme.fontSize.normal
                Layout.fillWidth: true
            }

            Text {
                text: qsTr("Playback is controlled from Maestro")
                color: Theme.colors.textSubtle
                font.pixelSize: Theme.fontSize.small
            }
        }

        Rectangle {
            implicitWidth: 1
            color: Theme.colors.border
            Layout.fillHeight: true
        }

        GridLayout {
            columns: 2
            columnSpacing: Theme.spacing.normal
            rowSpacing: Theme.spacing.small

            Text {
                text: qsTr("NETWORK")
                color: Theme.colors.textMuted
                font.pixelSize: Theme.fontSize.normal
                Layout.columnSpan: 2
            }

            Text {
                text: qsTr("IP address")
                color: Theme.colors.textSubtle
                font.pixelSize: Theme.fontSize.normal
            }

            TextInput {
                text: Greeter.message !== "" ? Greeter.message : qsTr("No network")
                readOnly: true
                selectByMouse: true
                color: Theme.colors.text
                font.pixelSize: Theme.fontSize.normal
            }

            Text {
                text: qsTr("Paired to")
                color: Theme.colors.textSubtle
                font.pixelSize: Theme.fontSize.normal
            }

            Text {
                text: root.backend.maestroConnected ? "Maestro" : qsTr("Not paired")
                color: Theme.colors.text
                font.pixelSize: Theme.fontSize.normal
            }
        }
    }
}
