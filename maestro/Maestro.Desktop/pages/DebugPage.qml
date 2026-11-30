import QtQuick
import QtQuick.Controls.Basic
import QtQuick.Layouts
import Amplify

Item {
    required property var spotify
    required property var playback

    ColumnLayout {
        anchors.fill: parent
        anchors.margins: Theme.spacing.normal
        spacing: Theme.spacing.normal

        TextField {
            placeholderText: qsTr("Path to a local audio file")
            Layout.fillWidth: true
            onTextChanged: playback.trackPath = text
            onAccepted: if (text.trim() !== "") playback.play(text)
        }

        ScrollView {
            Layout.fillWidth: true
            Layout.fillHeight: true

            TextArea {
                text: spotify.result
                readOnly: true
                selectByMouse: true
                wrapMode: TextEdit.Wrap
            }
        }
    }
}
