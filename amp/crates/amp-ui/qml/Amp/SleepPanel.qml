import QtQuick
import QtQuick.Layouts
import Amplify

Item {
    id: root

    required property var backend

    signal wakeRequested()

    RowLayout {
        anchors.centerIn: parent
        spacing: Theme.spacing.large

        ColumnLayout {
            spacing: Theme.spacing.small

            Text {
                text: qsTr("Amp")
                color: Theme.colors.text
                font.pixelSize: Theme.fontSize.title
                font.bold: true
            }

            Text {
                text: root.backend.ampName
                visible: text !== ""
                color: Theme.colors.textMuted
                font.pixelSize: Theme.fontSize.large
                elide: Text.ElideRight
                Layout.maximumWidth: root.width / 4
            }

            RowLayout {
                spacing: Theme.spacing.small

                AmplifyStatusDot {
                    online: root.backend.maestroConnected
                }

                Text {
                    text: root.backend.maestroConnected ? qsTr("Paired to: Maestro") : qsTr("Not paired")
                    color: Theme.colors.textMuted
                    font.pixelSize: Theme.fontSize.normal
                }
            }
        }



        Rectangle {
            implicitWidth: 1
            color: Theme.colors.border
            Layout.fillHeight: true
        }

        AmplifyTrackInfo {
            title: root.backend.trackTitle
            artist: root.backend.trackArtist
            artSource: root.backend.trackArtUrl
            artSize: Theme.size.controlHeight * 1.5
            titleSize: Theme.fontSize.large
            artistSize: Theme.fontSize.normal
            Layout.maximumWidth: root.width / 2
        }

        Rectangle {
            implicitWidth: 1
            color: Theme.colors.border
            Layout.fillHeight: true
        }

        Text {
            text: qsTr("Tap to wake")
            color: Theme.colors.textSubtle
            font.pixelSize: Theme.fontSize.normal
        }
    }

    MouseArea {
        anchors.fill: parent
        onClicked: root.wakeRequested()
    }
}
