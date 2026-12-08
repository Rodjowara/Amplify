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
    readonly property int maxVolumePercent: 100
    readonly property int tenthsPerDb: 10
    readonly property int tenthsPerDb: 10

    readonly property var sliders: [
        { label: qsTr("Gain"), from: -12, to: 12, value: 0, stepSize: 0.1, unit: " dB", isGain: true},
        { label: qsTr("Gain"), from: -12, to: 12, value: 0, stepSize: 0.1, unit: " dB", isGain: true},
        { label: qsTr("Delay"), from: 0, to: 30, value: 0, stepSize: 0.02, unit: " ms" },
        { label: qsTr("Crossover"), from: 40, to: 250, value: 120, stepSize: 1, fineStepSize: 0.1, unit: " Hz" }
    ]

    function percentToDb(percent: real): real {
        return root.minVolumeDb + (percent / root.maxVolumePercent) * (root.maxVolumeDb - root.minVolumeDb)
    }

    function dbToPercent(db: real): int {
        const normalized = (db - root.minVolumeDb) / (root.maxVolumeDb - root.minVolumeDb)
        return Math.round(normalized * root.maxVolumePercent)
    }

    function gainDbtoTenths(gainDb: real): int {
        return Math.round(gainDb * root.tenthsPerDb)
    }

    function gainDbtoTenths(gainDb: real): int {
        return Math.round(gainDb * root.tenthsPerDb)
    }

    GridLayout {
        anchors.centerIn: parent
        width: Math.min(parent.width - 2 * Theme.spacing.large, root.maxContentWidth)
        columns: root.gridColumns
        columnSpacing: Theme.spacing.large
        rowSpacing: Theme.spacing.large

        AmpLabeledSlider {
            id: volumeSlider

            readonly property int backendVolumePercent: root.backend.volumePercent
            property bool initialized: false

            label: qsTr("Volume")
            from: root.minVolumeDb
            to: root.maxVolumeDb
            stepSize: root.volumeStepDb
            unit: " dB"
            Layout.fillWidth: true
            Layout.preferredWidth: 1

            Component.onCompleted: {
                value = root.percentToDb(backendVolumePercent)
                initialized = true
            }
            onBackendVolumePercentChanged: {
                if (initialized && root.dbToPercent(value) !== backendVolumePercent)
                    value = root.percentToDb(backendVolumePercent)
            }
            onMoved: root.backend.volumePercent = root.dbToPercent(value)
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
                fineStepSize: modelData.fineStepSize ?? modelData.stepSize
                unit: modelData.unit
                Layout.fillWidth: true
                Layout.preferredWidth: 1

                onMoved: {
                    if (modelData.isGain) {
                        root.backend.gainTenthsDb = root.gainDbtoTenths(value)
                    }else if(modelData.label === qsTr("Delay")) {
                        root.backend.delayMsec = value
                    } else if(modelData.label === qsTr("Crossover")) {
                        root.backend.crossoverFreqHz = value
                    } else if(modelData.label === qsTr("Phase")) {
                        root.backend.phase = value
                    }
                }
            }
        }
    }
}