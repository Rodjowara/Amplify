import QtQuick
import QtQuick.Controls.Basic
import QtQuick.Layouts
import Amplify

Item {
    id: root

    property var amp

    ColumnLayout {
        anchors.centerIn: parent

        Label {
            text: root.amp ? qsTr("Tuning") + ": " + root.amp.name : ""
            color: Theme.colors.textMuted
            font.pixelSize: Theme.fontSize.large
            Layout.alignment: Qt.AlignHCenter
        }

        AmplifySlider {
            Layout.alignment: Qt.AlignHCenter
        }
    }
}
