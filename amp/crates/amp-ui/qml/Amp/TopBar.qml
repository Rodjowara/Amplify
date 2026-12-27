import QtQuick
import QtQuick.Controls
import QtQuick.Layouts
import Amplify
import amp_ui

Rectangle {
    id: root
    required property var backend
    signal sleepRequested()
    color: Theme.colors.surface
    implicitHeight: Theme.size.compactControlHeight

    RowLayout {
        anchors.fill: parent
        anchors.leftMargin: Theme.spacing.normal
        anchors.rightMargin: Theme.spacing.normal
        spacing: Theme.spacing.normal

        AmplifyButton {
            variant: AmplifyButton.Variant.Ghost
            display: AbstractButton.IconOnly
            text: qsTr("Sleep")
            icon.source: Icons.moon
            implicitWidth: Theme.size.compactControlHeight
            implicitHeight: Theme.size.compactControlHeight
            radius: Theme.radius.small
            onClicked: root.sleepRequested()
        }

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
