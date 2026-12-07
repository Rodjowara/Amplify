import QtQuick
import Amplify

Item {
    Column {
        anchors.centerIn: parent
        spacing: Theme.spacing.large

        Row {
            anchors.horizontalCenter: parent.horizontalCenter
            spacing: Theme.spacing.small

            AmplifyButton {
                text: qsTr("Left")
                checkable: true
                checked: true
            }

            AmplifyButton {
                text: qsTr("Right")
                checkable: true
            }

            AmplifyButton {
                text: qsTr("Woofer")
                checkable: true
            }
        }

        Row {
            anchors.horizontalCenter: parent.horizontalCenter
            spacing: Theme.spacing.small

            Text {
                anchors.verticalCenter: parent.verticalCenter
                rightPadding: Theme.spacing.small
                text: qsTr("Phase")
                color: Theme.colors.textSubtle
                font.pixelSize: Theme.fontSize.small
                font.capitalization: Font.AllUppercase
            }

            AmplifyButton {
                text: "0°"
                checkable: true
                autoExclusive: true
                checked: true
            }

            AmplifyButton {
                text: "180°"
                checkable: true
                autoExclusive: true
            }
        }

        Row {
            anchors.horizontalCenter: parent.horizontalCenter
            spacing: Theme.spacing.large

            AmplifyCheckBox {
                text: qsTr("Mute")
            }

            AmplifyCheckBox {
                text: qsTr("Solo")
            }
        }
    }
}
