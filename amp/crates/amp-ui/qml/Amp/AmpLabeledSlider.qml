import QtQuick
import QtQuick.Layouts
import Amplify

ColumnLayout {
    id: root

    property alias orientation: slider.orientation
    property alias from: slider.from
    property alias to: slider.to
    property alias value: slider.value
    property alias stepSize: slider.stepSize
    readonly property alias horizontal: slider.horizontal

    property string label: ""
    property string unit: ""

    signal moved()

    component StepButton: AmplifyButton {
        variant: AmplifyButton.Variant.Ghost
        textColor: Theme.colors.textMuted
        padding: 0
        implicitWidth: Theme.size.compactControlHeight
        implicitHeight: Theme.size.compactControlHeight
        radius: Theme.radius.round
        Layout.alignment: Qt.AlignCenter
    }

    spacing: Theme.spacing.small

    GridLayout {
        columns: root.horizontal ? 2 : 1
        rowSpacing: Theme.spacing.small
        columnSpacing: Theme.spacing.small
        Layout.fillHeight: false

        Text {
            text: root.label
            color: root.enabled ? Theme.colors.textSubtle : Theme.colors.disabledText
            font.pixelSize: Theme.fontSize.small
            font.capitalization: root.horizontal ? Font.AllUppercase : Font.MixedCase
            elide: Text.ElideRight
            horizontalAlignment: root.horizontal ? Text.AlignLeft : Text.AlignHCenter
            Layout.fillWidth: true
        }

        Text {
            text: Math.round(root.value) + root.unit
            color: root.enabled ? Theme.colors.textMuted : Theme.colors.disabledText
            font.pixelSize: Theme.fontSize.small
            horizontalAlignment: Text.AlignHCenter
            Layout.fillWidth: !root.horizontal
        }
    }

    GridLayout {
        rowSpacing: Theme.spacing.small
        columnSpacing: Theme.spacing.small

        StepButton {
            text: "-"
            enabled: slider.value > slider.from
            Layout.row: root.horizontal ? 0 : 2
            Layout.column: 0
            onClicked: {
                slider.decrease()
                root.moved()
            }
        }

        AmplifySlider {
            id: slider
            Layout.row: root.horizontal ? 0 : 1
            Layout.column: root.horizontal ? 1 : 0
            Layout.fillWidth: true
            Layout.fillHeight: !root.horizontal
            Layout.alignment: Qt.AlignCenter
            onMoved: root.moved()
        }

        StepButton {
            text: "+"
            enabled: slider.value < slider.to
            Layout.row: 0
            Layout.column: root.horizontal ? 2 : 0
            onClicked: {
                slider.increase()
                root.moved()
            }
        }
    }
}
