import QtQuick
import QtQuick.Layouts
import Amplify
import amp_ui

Rectangle {
    id: root
    required property var backend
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

        Text {
            text: root.backend.ampName
            color: Theme.colors.textSubtle
            font.pixelSize: Theme.fontSize.normal
            elide: Text.ElideRight
            Layout.fillWidth: true
        }

        Text {
            text: Greeter.message !== "" ? Greeter.message : qsTr("No network")
            color: Theme.colors.textSubtle
            font.pixelSize: Theme.fontSize.normal
        }

        AmplifyStatusDot {
            online: root.backend.maestroConnected
        }

        Text {
            text: root.backend.maestroConnected ? qsTr("Paired to: Maestro") : qsTr("Not paired")
            color: Theme.colors.text
            font.pixelSize: Theme.fontSize.normal
        }
    }
}
