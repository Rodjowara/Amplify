import QtQuick
import QtQuick.Layouts
import Amplify
import amp_ui

Item {
    required property var backend

    GridLayout {
        anchors.centerIn: parent
        columns: 2
        columnSpacing: Theme.spacing.normal
        rowSpacing: Theme.spacing.small

        Text {
            text: qsTr("NETWORK")
            color: Theme.colors.textMuted
            font.pixelSize: Theme.fontSize.normal
            Layout.columnSpan: 2
        }

        Text {
            text: qsTr("IP address")
            color: Theme.colors.textSubtle
            font.pixelSize: Theme.fontSize.normal
        }

        TextInput {
            text: Greeter.message !== "" ? Greeter.message : qsTr("No network")
            readOnly: true
            selectByMouse: true
            color: Theme.colors.text
            font.pixelSize: Theme.fontSize.normal
        }

        Text {
            text: qsTr("Paired to")
            color: Theme.colors.textSubtle
            font.pixelSize: Theme.fontSize.normal
        }

        Text {
            text: backend.maestroConnected ? "Maestro" : qsTr("Not connected")
            color: Theme.colors.text
            font.pixelSize: Theme.fontSize.normal
        }
    }
}
