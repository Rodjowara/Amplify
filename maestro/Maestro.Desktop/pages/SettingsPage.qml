import QtQuick
import QtQuick.Controls.Basic
import QtQuick.Layouts
import Amplify

Item {
    id: root

    required property var spotify

    ColumnLayout {
        anchors.centerIn: parent
        width: Math.min(parent.width - 2 * Theme.spacing.large, 420)
        spacing: Theme.spacing.normal

        Label {
            text: qsTr("Settings")
            color: Theme.colors.text
            font.pixelSize: Theme.fontSize.title
            Layout.alignment: Qt.AlignHCenter
            Layout.bottomMargin: Theme.spacing.large
        }

        Label {
            text: qsTr("Language")
            color: Theme.colors.textSubtle
            font.pixelSize: Theme.fontSize.small
            font.capitalization: Font.AllUppercase
        }

        ComboBox {
            model: ["English", "Italian", "Swedish", "Croatian"]
            Layout.fillWidth: true
        }

        Label {
            text: qsTr("Spotify account")
            color: Theme.colors.textSubtle
            font.pixelSize: Theme.fontSize.small
            font.capitalization: Font.AllUppercase
            Layout.topMargin: Theme.spacing.large
        }

        AmplifyButton {
            text: qsTr("Log in with Spotify")
            Layout.fillWidth: true
            onClicked: root.spotify.connect()
        }

        Label {
            text: root.spotify.isConnected ? qsTr("Connected") : qsTr("Not connected")
            color: root.spotify.isConnected ? Theme.colors.online : Theme.colors.textSubtle
            font.pixelSize: Theme.fontSize.normal
        }
    }
}