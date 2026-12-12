import QtQuick
import QtQuick.Layouts
import Amplify

ColumnLayout {
    id: root

    property alias orientation: slider.orientation
    property alias from: slider.from
    property alias to: slider.to
    property real value
    property alias stepSize: slider.stepSize
    readonly property alias horizontal: slider.horizontal

    property real fineStepSize: stepSize
    property string label: ""
    property string unit: ""
    property bool showPlusSign: false

    readonly property real effectiveFineStep: fineStepSize > 0 ? fineStepSize : stepSize
    readonly property int decimalPlaces: {
        const fraction = effectiveFineStep.toString().split(".")[1]
        return fraction ? fraction.length : 0
    }
    readonly property real roundedValue: Number(slider.value.toFixed(decimalPlaces)) + 0

    function formatValue(value: real): string {
        return (root.showPlusSign && value > 0 ? "+" : "") + value.toFixed(root.decimalPlaces) + root.unit
    }

    signal moved(real newValue)

    onValueChanged: slider.value = value
    Component.onCompleted: slider.value = value

    function stepBy(stepCount: int) {
        if (root.effectiveFineStep <= 0) {
            if (stepCount > 0)
                slider.increase()
            else
                slider.decrease()
        } else {
            const stepsFromMin = Math.round((slider.value - slider.from) / root.effectiveFineStep) + stepCount
            const unclamped = slider.from + stepsFromMin * root.effectiveFineStep
            const clamped = Math.min(slider.to, Math.max(slider.from, unclamped))
            slider.value = Number(clamped.toFixed(root.decimalPlaces))
        }
        root.moved(slider.value)
    }

    component StepButton: AmplifyButton {
        variant: AmplifyButton.Variant.Ghost
        textColor: Theme.colors.textMuted
        padding: 0
        implicitWidth: Theme.size.controlHeight
        implicitHeight: Theme.size.controlHeight
        radius: Theme.radius.round
        font.pixelSize: Theme.fontSize.large
        Layout.alignment: Qt.AlignCenter
    }

    spacing: Theme.spacing.normal

    TextMetrics {
        id: fromValueMetrics
        font.pixelSize: Theme.fontSize.normal
        text: root.formatValue(slider.from)
    }

    TextMetrics {
        id: toValueMetrics
        font.pixelSize: Theme.fontSize.normal
        text: root.formatValue(slider.to)
    }

    GridLayout {
        columns: 2
        rowSpacing: Theme.spacing.normal
        columnSpacing: Theme.spacing.normal
        Layout.fillHeight: false
        Layout.fillWidth: root.horizontal
        Layout.alignment: Qt.AlignHCenter

        Text {
            text: root.label
            color: root.enabled ? Theme.colors.textSubtle : Theme.colors.disabledText
            font.pixelSize: Theme.fontSize.normal
            font.capitalization: root.horizontal ? Font.AllUppercase : Font.MixedCase
            elide: Text.ElideRight
            horizontalAlignment: Text.AlignLeft
            Layout.fillWidth: root.horizontal
        }

        Text {
            text: root.formatValue(root.roundedValue)
            color: root.enabled ? Theme.colors.textMuted : Theme.colors.disabledText
            font.pixelSize: Theme.fontSize.normal
            horizontalAlignment: Text.AlignRight
            Layout.preferredWidth: Math.max(fromValueMetrics.advanceWidth, toValueMetrics.advanceWidth)
        }
    }

    GridLayout {
        rowSpacing: Theme.spacing.normal
        columnSpacing: Theme.spacing.normal

        StepButton {
            text: "-"
            enabled: root.roundedValue > slider.from
            Layout.row: root.horizontal ? 0 : 1
            Layout.column: 0
            onClicked: root.stepBy(-1)
        }

        AmplifySlider {
            id: slider
            handleTouchSize: Theme.size.controlHeight
            Layout.row: 0
            Layout.column: root.horizontal ? 1 : 0
            Layout.columnSpan: root.horizontal ? 1 : 2
            Layout.fillWidth: true
            Layout.fillHeight: !root.horizontal
            Layout.alignment: Qt.AlignCenter
            onMoved: root.moved(value)
        }

        StepButton {
            text: "+"
            enabled: root.roundedValue < slider.to
            Layout.row: root.horizontal ? 0 : 1
            Layout.column: root.horizontal ? 2 : 1
            onClicked: root.stepBy(1)
        }
    }
}
