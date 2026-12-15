import QtQuick
import QtQuick.Controls.Basic
import QtQuick.Controls.impl
import QtQuick.Dialogs
import QtQuick.Layouts
import Amplify

AbstractButton {
    id: root

    property string folderPath: ""
    property string dialogTitle: qsTr("Choose a folder")

    signal folderSelected(string folderUrl)

    implicitHeight: Theme.size.controlHeight
    leftPadding: Theme.spacing.normal
    rightPadding: Theme.spacing.normal
    onClicked: folderDialog.open()

    background: Rectangle {
        radius: Theme.radius.normal
        color: root.hovered ? Theme.colors.surfaceHover : Theme.colors.surface
        border.color: Theme.colors.border
    }

    contentItem: RowLayout {
        spacing: Theme.spacing.normal

        IconImage {
            source: Icons.folder
            color: Theme.colors.textSubtle
            sourceSize.width: Theme.size.icon
            sourceSize.height: Theme.size.icon
        }

        Label {
            text: root.folderPath || qsTr("Choose a folder")
            color: root.folderPath ? Theme.colors.text : Theme.colors.textSubtle
            font.pixelSize: Theme.fontSize.normal
            elide: Text.ElideMiddle
            Layout.fillWidth: true
        }

        Label {
            text: qsTr("Browse")
            color: Theme.colors.textSubtle
            font.pixelSize: Theme.fontSize.normal
        }
    }

    FolderDialog {
        id: folderDialog
        title: root.dialogTitle
        onAccepted: root.folderSelected(selectedFolder.toString())
    }
}
