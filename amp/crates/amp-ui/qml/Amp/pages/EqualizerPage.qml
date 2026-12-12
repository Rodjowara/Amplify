pragma ComponentBehavior: Bound
import QtQuick
import QtQuick.Layouts
import Amplify
import Amp

Item {
    id: root

    required property var backend

    readonly property var bands: ["31", "62", "125", "250", "500", "1k", "2k", "4k", "8k", "16k"]
    readonly property real minGainDb: -12
    readonly property real maxGainDb: 12
    readonly property real gainStepDb: 1

    RowLayout {
        anchors.fill: parent
        anchors.margins: Theme.spacing.normal
        spacing: Theme.spacing.normal

        Repeater {
            model: root.bands

            AmpLabeledSlider {
                required property string modelData
                required property int index

                orientation: Qt.Vertical
                label: modelData
                from: root.minGainDb
                to: root.maxGainDb
                stepSize: root.gainStepDb
                showPlusSign: true
                value: root.backend.eqGainsDb[index]

                Layout.fillWidth: true
                Layout.fillHeight: true

                onMoved: newValue => root.backend.set_eq_gain_db(index, newValue)
            }
        }
    }
}
