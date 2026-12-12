pragma ComponentBehavior: Bound
import QtQuick
import QtQuick.Layouts
import Amplify
import Amp

Item {
    id: root

    required property var backend

    readonly property int gridColumns: 2
    readonly property int maxContentWidth: gridColumns * Theme.size.pageContentMaxWidth + (gridColumns - 1) * Theme.spacing.large
    readonly property real minVolumeDb: -60
    readonly property real maxVolumeDb: 0
    readonly property real volumeStepDb: 0.3
    readonly property real tenthsPerDb: 10

    GridLayout {
        anchors.centerIn: parent
        width: Math.min(parent.width - 2 * Theme.spacing.large, root.maxContentWidth)
        columns: root.gridColumns
        columnSpacing: Theme.spacing.large
        rowSpacing: Theme.spacing.large

        AmpLabeledSlider {
            label: qsTr("Volume")
            from: root.minVolumeDb
            to: root.maxVolumeDb
            stepSize: root.volumeStepDb
            unit: " dB"
            value: root.backend.volumeDb
            Layout.fillWidth: true
            Layout.preferredWidth: 1
            onMoved: newValue => root.backend.volumeDb = newValue
        }

        AmpLabeledSlider {
            label: qsTr("Gain")
            from: -12
            to: 12
            stepSize: 0.1
            unit: " dB"
            value: root.backend.gainTenthsDb / root.tenthsPerDb
            Layout.fillWidth: true
            Layout.preferredWidth: 1
            onMoved: newValue => root.backend.gainTenthsDb = Math.round(newValue * root.tenthsPerDb)
        }

        AmpLabeledSlider {
            label: qsTr("Delay")
            from: 0
            to: 30
            stepSize: 0.02
            unit: " ms"
            value: root.backend.delayMsec
            Layout.fillWidth: true
            Layout.preferredWidth: 1
            onMoved: newValue => root.backend.delayMsec = newValue
        }

        AmpLabeledSlider {
            label: qsTr("Crossover")
            logarithmic: true
            from: 20
            to: 20000
            stepSize: 0.001
            fineStepSize: 1
            unit: " Hz"
            value: root.backend.crossoverHz
            Layout.fillWidth: true
            Layout.preferredWidth: 1
            onMoved: newValue => root.backend.crossoverHz = newValue
        }
    }
}