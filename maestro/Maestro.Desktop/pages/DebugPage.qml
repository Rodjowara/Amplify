import QtQuick
import QtQuick.Controls.Basic
import QtQuick.Layouts
import Amplify

Item {
    required property var spotify
    required property var playlist

    ColumnLayout {
        anchors.fill: parent
        anchors.margins: Theme.spacing.normal
        spacing: Theme.spacing.normal

        RowLayout {
            spacing: Theme.spacing.normal
            Layout.fillWidth: true

            TextField {
                id: pathField
                placeholderText: qsTr("Path to a local audio file")
                Layout.fillWidth: true
                onAccepted: if (text.trim() !== "") playlist.addFile(text)
            }

            AmplifyButton {
                text: qsTr("Add to playlist")
                enabled: pathField.text.trim() !== ""
                onClicked: playlist.addFile(pathField.text)
            }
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
