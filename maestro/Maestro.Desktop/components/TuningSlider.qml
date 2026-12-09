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
    property real fineStepSize: 0

    readonly property int decimals: {
        const fraction = String(fineStepSize > 0 ? fineStepSize : stepSize).split(".")[1]
        return fraction ? fraction.length : 0
    }

    signal moved()

    function stepFine(direction: int) {
        const stepped = Number((slider.value + direction * root.fineStepSize).toFixed(root.decimals))
        slider.value = Math.min(slider.to, Math.max(slider.from, stepped))
        root.moved()
    }

    component FineStepButton: AmplifyButton {
        visible: root.fineStepSize > 0
        variant: AmplifyButton.Variant.Ghost
        implicitWidth: Theme.size.compactControlHeight
        implicitHeight: Theme.size.compactControlHeight
        radius: Theme.radius.round
    }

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
            text: root.value.toFixed(root.decimals) + root.unit
            color: root.enabled ? Theme.colors.textMuted : Theme.colors.disabledText
            font.pixelSize: Theme.fontSize.small
        }
    }

    RowLayout {
        spacing: Theme.spacing.small
        Layout.fillWidth: true

        FineStepButton {
            text: "-"
            enabled: root.value > root.from
            onClicked: root.stepFine(-1)
        }

        AmplifySlider {
            id: slider
            snapMode: Slider.SnapAlways
            Layout.fillWidth: true
            onMoved: root.moved()
        }

        FineStepButton {
            text: "+"
            enabled: root.value < root.to
            onClicked: root.stepFine(1)
        }
    }
}
