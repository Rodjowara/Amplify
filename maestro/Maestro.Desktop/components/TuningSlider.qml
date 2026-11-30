import QtQuick
import QtQuick.Controls.Basic
import QtQuick.Layouts
import Amplify

ColumnLayout {
    id: root

    property string label: ""
    property string unit: ""
    property alias from: slider.from
    property alias to: slider.to
    property alias value: slider.value
    property alias stepSize: slider.stepSize

    signal moved()

    spacing: Theme.spacing.small

    RowLayout {
        Layout.fillWidth: true

        Label {
            text: root.label
            color: root.enabled ? Theme.colors.textSubtle : Theme.colors.disabledText
            font.pixelSize: Theme.fontSize.small
            font.capitalization: Font.AllUppercase
            elide: Text.ElideRight
            Layout.fillWidth: true
        }

        Label {
            text: Math.round(root.value) + root.unit
            color: root.enabled ? Theme.colors.textMuted : Theme.colors.disabledText
            font.pixelSize: Theme.fontSize.small
        }
    }

    AmplifySlider {
        id: slider
        Layout.fillWidth: true
        onMoved: root.moved()
    }
}
