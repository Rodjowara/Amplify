import QtQuick
import QtQuick.Layouts
import Amplify

Rectangle {
    color: Theme.colors.surface
    implicitHeight: Theme.size.compactControlHeight

    RowLayout {
        anchors.fill: parent
        anchors.leftMargin: Theme.spacing.normal
        anchors.rightMargin: Theme.spacing.normal
        spacing: Theme.spacing.normal

        Text {
            text: qsTr("Amp")
            color: Theme.colors.text
            font.pixelSize: Theme.fontSize.normal
            font.bold: true
        }

        Item { Layout.fillWidth: true }
    }
}
