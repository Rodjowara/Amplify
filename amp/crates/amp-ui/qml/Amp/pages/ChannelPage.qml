import QtQuick
import Amplify

Item {
    id: root

    required property var backend

    Column {
        anchors.centerIn: parent
        spacing: Theme.spacing.large

        Row {
            anchors.horizontalCenter: parent.horizontalCenter
            spacing: Theme.spacing.normal

            AmplifyButton {
                text: qsTr("Left")
                checkable: true
                checked: root.backend.leftChannel
                onToggled: root.backend.leftChannel = checked
                horizontalPadding: Theme.spacing.large
            }

            AmplifyButton {
                text: qsTr("Right")
                checkable: true
                checked: root.backend.rightChannel
                onToggled: root.backend.rightChannel = checked
                horizontalPadding: Theme.spacing.large
            }

            AmplifyButton {
                text: qsTr("Woofer")
                checkable: true
                checked: root.backend.wooferChannel
                onToggled: root.backend.wooferChannel = checked
                horizontalPadding: Theme.spacing.large
            }
        }

        Row {
            anchors.horizontalCenter: parent.horizontalCenter
            spacing: Theme.spacing.normal

            Text {
                anchors.verticalCenter: parent.verticalCenter
                rightPadding: Theme.spacing.small
                text: qsTr("Phase")
                color: Theme.colors.textSubtle
                font.pixelSize: Theme.fontSize.normal
                font.capitalization: Font.AllUppercase
            }

            AmplifyButton {
                text: "0°"
                checkable: true
                autoExclusive: true
                checked: !root.backend.phase
                onToggled: if (checked) root.backend.phase = false
                horizontalPadding: Theme.spacing.large
            }

            AmplifyButton {
                text: "180°"
                checkable: true
                autoExclusive: true
                checked: root.backend.phase
                onToggled: if (checked) root.backend.phase = true
                horizontalPadding: Theme.spacing.large
            }
        }

        Row {
            anchors.horizontalCenter: parent.horizontalCenter
            spacing: Theme.spacing.large

            AmplifyCheckBox {
                text: qsTr("Mute")
                checked: root.backend.muted
                onToggled: root.backend.muted = checked
                implicitHeight: Theme.size.controlHeight
            }

            AmplifyCheckBox {
                text: qsTr("Solo")
                checked: root.backend.solo
                onToggled: root.backend.solo = checked
                implicitHeight: Theme.size.controlHeight
            }
        }
    }
}
