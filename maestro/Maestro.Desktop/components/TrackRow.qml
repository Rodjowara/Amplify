import QtQuick
import QtQuick.Controls.Basic
import QtQuick.Layouts
import Amplify

ItemDelegate {
    id: control

    property string title: ""
    property string artist: ""
    property string album: ""
    property string duration: ""
    property url artSource: ""

    padding: Theme.spacing.small
    focusPolicy: Qt.NoFocus

    background: Rectangle {
        radius: Theme.radius.small
        color: control.hovered ? Theme.colors.surfaceHover : "transparent"
    }

    contentItem: RowLayout {
        spacing: Theme.spacing.normal

        AmplifyTrackInfo {
            title: control.title
            artist: [control.artist, control.album].filter(part => part !== "").join(" · ")
            artSource: control.artSource
            artSize: Theme.size.compactControlHeight
            Layout.fillWidth: true
        }

        Label {
            text: control.duration
            color: Theme.colors.textSubtle
            font.pixelSize: Theme.fontSize.small
        }
    }
}
