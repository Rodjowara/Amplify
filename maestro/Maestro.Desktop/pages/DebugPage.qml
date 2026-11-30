import QtQuick
import QtQuick.Controls.Basic
import QtQuick.Layouts
import Amplify

Item {
    required property var spotify
    required property var dummy
    required property var playback

    readonly property int searchDebounceMs: 300

    Timer {
        id: searchDebounce
        interval: searchDebounceMs
        onTriggered: if (searchField.text.trim() !== "") spotify.search(searchField.text)
    }

    ColumnLayout {
        anchors.fill: parent
        anchors.margins: Theme.spacing.normal
        spacing: Theme.spacing.normal

        RowLayout {
            spacing: Theme.spacing.normal
            Layout.fillWidth: true

            AmplifyButton {
                text: qsTr("Send gRPC message")
                horizontalPadding: Theme.spacing.large
                onClicked: dummy.ping()
            }

            Label {
                text: dummy.pingResponse !== "" ? dummy.pingResponse : qsTr("No response yet")
                color: dummy.pingResponse !== "" ? Theme.colors.text : Theme.colors.textSubtle
                elide: Text.ElideRight
                Layout.fillWidth: true
            }
        }

        TextField {
            placeholderText: qsTr("Path to a local audio file")
            Layout.fillWidth: true
            onTextChanged: playback.trackPath = text
            onAccepted: if (text.trim() !== "") playback.play(text)
        }

        AmplifyButton {
            text: qsTr("Connect Spotify")
            onClicked: spotify.connect()
        }

        TextField {
            id: searchField
            placeholderText: qsTr("Search tracks")
            Layout.fillWidth: true
            onTextChanged: searchDebounce.restart()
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
