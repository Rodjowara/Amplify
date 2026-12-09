pragma ComponentBehavior: Bound
import QtQuick
import QtQuick.Controls.Basic
import QtQuick.Layouts
import Amplify
import components

Item {
    id: root

    property var amp

    readonly property bool ampOnline: !!root.amp && root.amp.isOnline
    readonly property int maxContentWidth: 640
    readonly property int eqSliderHeight: 160
    readonly property var eqBands: ["31 Hz", "62 Hz", "125 Hz", "250 Hz", "500 Hz", "1 kHz", "2 kHz", "4 kHz", "8 kHz", "16 kHz"]
    readonly property real eqMinGainDb: -12
    readonly property real eqMaxGainDb: 12

    signal removeRequested()

    component SectionLabel: Label {
        color: enabled ? Theme.colors.textSubtle : Theme.colors.disabledText
        font.pixelSize: Theme.fontSize.small
        font.capitalization: Font.AllUppercase
    }

    ScrollView {
        id: scroll
        anchors.fill: parent
        contentWidth: availableWidth
        topPadding: Theme.spacing.large
        bottomPadding: Theme.spacing.large

        ColumnLayout {
            x: (scroll.availableWidth - width) / 2
            width: Math.min(scroll.availableWidth - 2 * Theme.spacing.large, root.maxContentWidth)
            spacing: Theme.spacing.large

            RowLayout {
                spacing: Theme.spacing.small

                Label {
                    text: qsTr("Tuning") + " -"
                    color: Theme.colors.textMuted
                    font.pixelSize: Theme.fontSize.large
                }

                Label {
                    text: root.amp ? root.amp.name : ""
                    color: Theme.colors.text
                    font.pixelSize: Theme.fontSize.large
                    font.bold: true
                    elide: Text.ElideRight
                    Layout.fillWidth: true
                }

                AmplifyStatusDot {
                    online: root.ampOnline
                }

                Label {
                    text: root.ampOnline ? qsTr("Online") : qsTr("Offline")
                    color: Theme.colors.textSubtle
                    font.pixelSize: Theme.fontSize.small
                }

                AmplifyButton {
                    variant: AmplifyButton.Variant.Ghost
                    text: qsTr("Remove")
                    implicitHeight: Theme.size.compactControlHeight
                    horizontalPadding: Theme.spacing.normal
                    onClicked: removeDialog.open()
                }
            }

            ColumnLayout {
                enabled: root.ampOnline
                spacing: Theme.spacing.large
                Layout.fillWidth: true

                ColumnLayout {
                    spacing: Theme.spacing.small

                    SectionLabel {
                        text: qsTr("Channel assignment")
                    }

                    // TODO(#34): send the selected channels to the amp.
                    RowLayout {
                        spacing: Theme.spacing.small

                        Repeater {
                            model: [qsTr("Left"), qsTr("Right"), qsTr("Woofer")]

                            AmplifyButton {
                                required property string modelData

                                text: modelData
                                checkable: true
                                implicitHeight: Theme.size.compactControlHeight
                                horizontalPadding: Theme.spacing.large
                            }
                        }
                    }
                }

                RowLayout {
                    spacing: Theme.spacing.large
                    Layout.fillWidth: true

                    TuningSlider {
                        label: qsTr("Volume / Gain")
                        unit: "%"
                        from: 0
                        to: 100
                        stepSize: 1
                        value: root.amp ? root.amp.volume : 0
                        Layout.fillWidth: true
                        onMoved: root.amp.setVolume(value)
                    }

                    // TODO(#37, #38): mute and solo the amp.
                    AmplifyCheckBox {
                        text: qsTr("Mute")
                        Layout.alignment: Qt.AlignBottom
                    }

                    AmplifyCheckBox {
                        text: qsTr("Solo")
                        Layout.alignment: Qt.AlignBottom
                    }
                }

                // TODO(#36, #39): send delay and crossover to the amp.
                RowLayout {
                    spacing: Theme.spacing.large
                    Layout.fillWidth: true

                    TuningSlider {
                        label: qsTr("Delay / Phase")
                        unit: " ms"
                        from: 0
                        to: 50
                        stepSize: 1
                        Layout.fillWidth: true
                    }

                    TuningSlider {
                        label: qsTr("Crossover frequency")
                        unit: " Hz"
                        from: 40
                        to: 250
                        stepSize: 5
                        value: 120
                        Layout.fillWidth: true
                    }
                }

                ColumnLayout {
                    spacing: Theme.spacing.small
                    Layout.fillWidth: true

                    SectionLabel {
                        text: qsTr("Equalizer")
                    }

                    // TODO(#40): send the EQ bands to the amp.
                    RowLayout {
                        spacing: Theme.spacing.small
                        Layout.fillWidth: true

                        Repeater {
                            model: root.eqBands

                            ColumnLayout {
                                id: band

                                required property string modelData

                                spacing: Theme.spacing.small
                                Layout.fillWidth: true
                                Layout.preferredWidth: 1

                                Label {
                                    text: (bandSlider.value > 0 ? "+" : "") + Math.round(bandSlider.value) + " dB"
                                    color: band.enabled ? Theme.colors.textMuted : Theme.colors.disabledText
                                    font.pixelSize: Theme.fontSize.small
                                    horizontalAlignment: Text.AlignHCenter
                                    Layout.fillWidth: true
                                }

                                AmplifySlider {
                                    id: bandSlider
                                    orientation: Qt.Vertical
                                    from: root.eqMinGainDb
                                    to: root.eqMaxGainDb
                                    stepSize: 1
                                    value: 0
                                    Layout.preferredHeight: root.eqSliderHeight
                                    Layout.alignment: Qt.AlignHCenter
                                }

                                Label {
                                    text: band.modelData
                                    color: band.enabled ? Theme.colors.textSubtle : Theme.colors.disabledText
                                    font.pixelSize: Theme.fontSize.small
                                    horizontalAlignment: Text.AlignHCenter
                                    Layout.fillWidth: true
                                }
                            }
                        }
                    }
                }
            }
        }
    }

    MaestroDialog {
        id: removeDialog
        title: qsTr("Remove amp")
        acceptText: qsTr("Remove")
        onAcceptClicked: {
            accept()
            root.removeRequested()
        }

        Label {
            text: qsTr("Remove %1 from Maestro?").arg(root.amp ? root.amp.name : "")
            color: Theme.colors.textMuted
            font.pixelSize: Theme.fontSize.normal
            wrapMode: Text.WordWrap
            width: parent.width
        }
    }
}
