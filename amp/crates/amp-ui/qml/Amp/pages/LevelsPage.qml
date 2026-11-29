pragma ComponentBehavior: Bound
import QtQuick
import QtQuick.Layouts
import Amplify
import Amp

Item {
    id: root

    required property var backend

    readonly property int maxContentWidth: 480
    readonly property var sliders: [
        { label: qsTr("Delay"), from: 0, to: 50, value: 0, stepSize: 1, unit: " ms" },
        { label: qsTr("Crossover"), from: 40, to: 250, value: 120, stepSize: 5, unit: " Hz" }
    ]

    ColumnLayout {
        anchors.centerIn: parent
        width: Math.min(parent.width - 2 * Theme.spacing.large, root.maxContentWidth)
        spacing: Theme.spacing.large

        AmpLabeledSlider {
            label: qsTr("Volume / Gain")
            from: 0
            to: 100
            value: root.backend.volumePercent
            stepSize: 1
            unit: "%"
            Layout.fillWidth: true
            onMoved: root.backend.volumePercent = Math.round(value)
        }

        Repeater {
            model: root.sliders

            AmpLabeledSlider {
                required property var modelData

                label: modelData.label
                from: modelData.from
                to: modelData.to
                value: modelData.value
                stepSize: modelData.stepSize
                unit: modelData.unit
                Layout.fillWidth: true
            }
        }
    }
}
