import QtQuick
import QtQuick.Controls.Basic
import QtQuick.Layouts
import Amplify
import components

Item {
    id: root

    required property var spotify
    required property var settings

    ColumnLayout {
        anchors.centerIn: parent
        width: Math.min(parent.width - 2 * Theme.spacing.large, Theme.size.pageContentMaxWidth)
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
            readonly property var languages: [
                { label: "English", code: "" },
                { label: "Italian", code: "it" },
                { label: "Swedish", code: "sv" },
                { label: "Croatian", code: "hr" }
            ]
            model: languages
            textRole: "label"
            valueRole: "code"
            currentIndex: Math.max(0, languages.findIndex(language => language.code === Qt.uiLanguage))
            onActivated: Qt.uiLanguage = currentValue
            Layout.fillWidth: true
            palette.light: Theme.colors.primary
            palette.midlight: Theme.colors.primary
            palette.highlightedText: Theme.colors.primaryText
            palette.mid: Theme.colors.primarySubtle
            indicator: null
        }

        Label {
            text: qsTr("Spotify account")
            color: Theme.colors.textSubtle
            font.pixelSize: Theme.fontSize.small
            font.capitalization: Font.AllUppercase
            Layout.topMargin: Theme.spacing.large
        }

        AmplifyButton {
            text: root.spotify.isConnected ? qsTr("Log out")
                : root.spotify.isConnecting ? qsTr("Connecting…") : qsTr("Log in with Spotify")
            enabled: !root.spotify.isConnecting
            Layout.fillWidth: true
            onClicked: root.spotify.isConnected ? root.spotify.disconnect() : root.spotify.connect()
        }

        Label {
            text: root.spotify.isConnected ? qsTr("Connected as %1").arg(root.spotify.displayName) : qsTr("Not connected")
            color: root.spotify.isConnected ? Theme.colors.online : Theme.colors.textSubtle
            font.pixelSize: Theme.fontSize.normal
        }

        Label {
            text: qsTr("Music folder")
            color: Theme.colors.textSubtle
            font.pixelSize: Theme.fontSize.small
            font.capitalization: Font.AllUppercase
            Layout.topMargin: Theme.spacing.large
        }

        SelectFolderField {
            folderPath: root.settings.musicFolder
            dialogTitle: qsTr("Choose music folder")
            onFolderSelected: folderUrl => root.settings.setMusicFolder(folderUrl)
            Layout.fillWidth: true
        }
    }
}