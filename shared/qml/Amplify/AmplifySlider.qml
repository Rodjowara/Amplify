import QtQuick
import QtQuick.Controls.Basic

// Horizontal or vertical slider in the Amplify style (seek bar, volume, levels, EQ bands).
// All Slider properties (from, to, value, stepSize, orientation...) work as usual.
Slider {
    id: control

    property color fillColor: Theme.colors.primary
    property color trackColor: Theme.colors.disabled
    property int handleTouchSize: Theme.size.sliderHandle
    readonly property real trackInset: (handleTouchSize - Theme.size.sliderHandle) / 2

    focusPolicy: Qt.NoFocus

    background: Rectangle {
        x: control.leftPadding + (control.horizontal ? control.trackInset : (control.availableWidth - width) / 2)
        y: control.topPadding + (control.horizontal ? (control.availableHeight - height) / 2 : control.trackInset)
        implicitWidth: control.horizontal ? 200 : Theme.size.sliderTrack
        implicitHeight: control.horizontal ? Theme.size.sliderTrack : 200
        width: control.horizontal ? control.availableWidth - 2 * control.trackInset : implicitWidth
        height: control.horizontal ? implicitHeight : control.availableHeight - 2 * control.trackInset
        radius: Theme.size.sliderTrack / 2
        color: control.trackColor

        // Filled part: from the start to the handle (bottom-up when vertical).
        Rectangle {
            readonly property real handleCenter: Theme.size.sliderHandle / 2
                + control.visualPosition * ((control.horizontal ? parent.width : parent.height) - Theme.size.sliderHandle)

            width: control.horizontal ? handleCenter : parent.width
            height: control.horizontal ? parent.height : parent.height - handleCenter
            y: control.horizontal ? 0 : handleCenter
            radius: parent.radius
            color: control.enabled ? control.fillColor : Theme.colors.disabledText
        }
    }

    handle: Item {
        x: control.leftPadding + (control.horizontal
            ? control.visualPosition * (control.availableWidth - width)
            : (control.availableWidth - width) / 2)
        y: control.topPadding + (control.horizontal
            ? (control.availableHeight - height) / 2
            : control.visualPosition * (control.availableHeight - height))
        implicitWidth: control.handleTouchSize
        implicitHeight: control.handleTouchSize

        Rectangle {
            anchors.centerIn: parent
            width: Theme.size.sliderHandle
            height: Theme.size.sliderHandle
            radius: width / 2
            color: control.enabled ? Theme.colors.text : Theme.colors.disabledText
        }
    }
}
