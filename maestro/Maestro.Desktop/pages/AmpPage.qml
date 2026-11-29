import QtQuick
import QtQuick.Controls.Basic
import QtQuick.Layouts
import Amplify

Item {
    id: root

    property var amp
    readonly property int maxVolume: 100

    ColumnLayout {
        anchors.centerIn: parent

        Label {
            text: root.amp ? qsTr("Tuning") + ": " + root.amp.name : ""
            color: Theme.colors.textMuted
            font.pixelSize: Theme.fontSize.large
            Layout.alignment: Qt.AlignHCenter
        }

        AmplifySlider {
            enabled: !!root.amp
            to: root.maxVolume
            stepSize: 1
            value: root.amp ? root.amp.volume : 0
            Layout.alignment: Qt.AlignHCenter
            onMoved: root.amp.setVolume(value)
        }
    }
}
