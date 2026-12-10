pragma ComponentBehavior: Bound
import QtQuick
import QtQuick.Controls.Basic
import QtQuick.Layouts
import Amplify
import components

Item {
    id: root

    property var amp

    readonly property bool ampOnline: root.amp.isOnline
    readonly property int maxContentWidth: 640
    readonly property int eqSliderHeight: 160
    readonly property var eqBands: ["31 Hz", "62 Hz", "125 Hz", "250 Hz", "500 Hz", "1 kHz", "2 kHz", "4 kHz", "8 kHz", "16 kHz"]
    readonly property real eqMinGainDb: -12
    readonly property real eqMaxGainDb: 12
    readonly property real minVolumeDb: -60
    readonly property real maxVolumeDb: 0
    readonly property real volumeStepDb: 0.3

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
                    text: root.amp.name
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

                    RowLayout {
                        spacing: Theme.spacing.small

                        AmplifyButton {
                            text: qsTr("Left")
                            checkable: true
                            checked: root.amp.left
                            implicitHeight: Theme.size.compactControlHeight
                            horizontalPadding: Theme.spacing.large
                            onToggled: root.amp.setLeft(checked)
                        }

                        AmplifyButton {
                            text: qsTr("Right")
                            checkable: true
                            checked: root.amp.right
                            implicitHeight: Theme.size.compactControlHeight
                            horizontalPadding: Theme.spacing.large
                            onToggled: root.amp.setRight(checked)
                        }

                        AmplifyButton {
                            text: qsTr("Woofer")
                            checkable: true
                            checked: root.amp.woofer
                            implicitHeight: Theme.size.compactControlHeight
                            horizontalPadding: Theme.spacing.large
                            onToggled: root.amp.setWoofer(checked)
                        }
                    }
                }

                RowLayout {
                    spacing: Theme.spacing.large
                    Layout.fillWidth: true

                    TuningSlider {
                        label: qsTr("Volume")
                        unit: " dB"
                        from: root.minVolumeDb
                        to: root.maxVolumeDb
                        stepSize: root.volumeStepDb
                        value: root.amp.volumeDb
                        Layout.fillWidth: true
                        onMoved: root.amp.setVolume(value)
                    }

                    AmplifyCheckBox {
                        text: qsTr("Mute")
                        checked: root.amp.muted
                        Layout.alignment: Qt.AlignBottom
                        onToggled: root.amp.setMuted(checked)
                    }

                    AmplifyCheckBox {
                        text: qsTr("Solo")
                        checked: root.amp.solo
                        Layout.alignment: Qt.AlignBottom
                        onToggled: root.amp.setSolo(checked)
                    }
                }

                RowLayout {
                    spacing: Theme.spacing.large
                    Layout.fillWidth: true

                    TuningSlider {
                        label: qsTr("Gain")
                        unit: " dB"
                        from: -12
                        to: 12
                        stepSize: 0.1
                        value: root.amp.gainDb
                        Layout.fillWidth: true
                        onMoved: root.amp.setGain(value)
                    }

                    TuningSlider {
                        label: qsTr("Delay")
                        unit: " ms"
                        from: 0
                        to: 30
                        stepSize: 0.02
                        value: root.amp.delayMs
                        Layout.fillWidth: true
                        onMoved: root.amp.setDelay(value)
                    }
                }

                RowLayout {
                    spacing: Theme.spacing.large
                    Layout.fillWidth: true

                    TuningSlider {
                        label: qsTr("Crossover frequency")
                        unit: " Hz"
                        from: 40
                        to: 250
                        stepSize: 1
                        fineStepSize: 0.1
                        value: root.amp.crossoverHz
                        Layout.fillWidth: true
                        onMoved: root.amp.setCrossoverFrequency(value)
                    }

                    ColumnLayout {
                        spacing: Theme.spacing.small
                        Layout.alignment: Qt.AlignBottom

                        SectionLabel {
                            text: qsTr("Phase")
                        }

                        RowLayout {
                            spacing: Theme.spacing.small

                            AmplifyButton {
                                text: "0°"
                                checkable: true
                                autoExclusive: true
                                checked: !root.amp.phase
                                implicitHeight: Theme.size.compactControlHeight
                                horizontalPadding: Theme.spacing.large
                                onToggled: root.amp.setPhase(!checked)
                            }

                            AmplifyButton {
                                text: "180°"
                                checkable: true
                                autoExclusive: true
                                checked: root.amp.phase
                                implicitHeight: Theme.size.compactControlHeight
                                horizontalPadding: Theme.spacing.large
                                onToggled: root.amp.setPhase(checked)
                            }
                        }
                    }
                }

                ColumnLayout {
                    spacing: Theme.spacing.small
                    Layout.fillWidth: true

                    SectionLabel {
                        text: qsTr("Equalizer")
                    }

                    RowLayout {
                        spacing: Theme.spacing.small
                        Layout.fillWidth: true

                        Repeater {
                            model: root.amp.eqBands

                            ColumnLayout {
                                id: band

                                required property var item
                                required property int index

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
                                    value: band.item.gainDb
                                    Layout.preferredHeight: root.eqSliderHeight
                                    Layout.alignment: Qt.AlignHCenter
                                    onMoved: band.item.setGain(Math.round(value))
                                }

                                Label {
                                    text: root.eqBands[band.index]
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
            text: qsTr("Remove %1 from Maestro?").arg(root.amp.name)
            color: Theme.colors.textMuted
            font.pixelSize: Theme.fontSize.normal
            wrapMode: Text.WordWrap
            width: parent.width
        }
    }
}
