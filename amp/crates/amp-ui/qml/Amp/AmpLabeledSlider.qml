import QtQuick
import QtQuick.Layouts
import Amplify

ColumnLayout {
    id: root

    property alias orientation: slider.orientation
    property real from: 0
    property real to: 1
    property real value
    property alias stepSize: slider.stepSize
    readonly property alias horizontal: slider.horizontal

    property bool logarithmic: false
    property real fineStepSize: stepSize
    property string label: ""
    property string unit: ""
    property bool showPlusSign: false

    readonly property real minPosition: 0
    readonly property real maxPosition: 1
    readonly property real effectiveFineStep: fineStepSize > 0 ? fineStepSize : stepSize
    readonly property int decimalPlaces: {
        const fraction = effectiveFineStep.toString().split(".")[1]
        return fraction ? fraction.length : 0
    }
    readonly property real currentValue: root.fromPosition(slider.value)
    readonly property real roundedValue: Number(root.currentValue.toFixed(decimalPlaces)) + 0

    signal moved(real newValue)

    onValueChanged: slider.value = root.toPosition(value)
    Component.onCompleted: slider.value = root.toPosition(value)

    function toPosition(realValue: real): real {
        if (!root.logarithmic)
            return realValue
        const clamped = Math.min(root.to, Math.max(root.from, realValue))
        return Math.log(clamped / root.from) / Math.log(root.to / root.from)
    }

    function fromPosition(position: real): real {
        if (!root.logarithmic)
            return position
        return root.from * Math.pow(root.to / root.from, position)
    }

    function stepBy(stepCount: int) {
        if (root.effectiveFineStep <= 0) {
            if (stepCount > 0)
                slider.increase()
            else
                slider.decrease()
        } else {
            const stepsFromMin = Math.round((root.currentValue - root.from) / root.effectiveFineStep) + stepCount
            const unclamped = root.from + stepsFromMin * root.effectiveFineStep
            const clamped = Math.min(root.to, Math.max(root.from, unclamped))
            slider.value = root.toPosition(Number(clamped.toFixed(root.decimalPlaces)))
        }
        root.moved(root.logarithmic ? root.roundedValue : slider.value)
    }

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
            text: (root.showPlusSign && root.roundedValue > 0 ? "+" : "") + root.roundedValue.toFixed(root.decimalPlaces) + root.unit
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
            enabled: root.roundedValue > root.from
            Layout.row: root.horizontal ? 0 : 2
            Layout.column: 0
            onClicked: root.stepBy(-1)
        }

        AmplifySlider {
            id: slider
            from: root.logarithmic ? root.minPosition : root.from
            to: root.logarithmic ? root.maxPosition : root.to
            Layout.row: root.horizontal ? 0 : 1
            Layout.column: root.horizontal ? 1 : 0
            Layout.fillWidth: true
            Layout.fillHeight: !root.horizontal
            Layout.alignment: Qt.AlignCenter
            onMoved: root.moved(root.logarithmic ? root.roundedValue : value)
        }

        StepButton {
            text: "+"
            enabled: root.roundedValue < root.to
            Layout.row: 0
            Layout.column: root.horizontal ? 2 : 0
            onClicked: root.stepBy(1)
        }
    }
}