import QtQuick
import QtQuick.Controls.impl
import Amplify

DropArea {
    id: root

    keys: ["text/uri-list"]

    Rectangle {
        anchors.fill: parent
        visible: root.containsDrag
        color: Theme.colors.background

        IconImage {
            anchors.centerIn: parent
            source: Icons.folderOpen
            color: Theme.colors.text
            sourceSize.width: Theme.size.largeIcon
            sourceSize.height: Theme.size.largeIcon
        }
    }
}
