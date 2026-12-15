import QtQuick
import QtQuick.Controls.Basic
import QtQuick.Layouts
import Amplify

// Left sidebar: logo, navigation to Playlist and Settings, and the list of amps.
// Clicking an amp opens its Tuning page. `vm` is a SidebarViewModel.
Rectangle {
    id: root

    required property var vm

    property bool collapsed: false
    readonly property int expandedWidth: 240

    signal addAmpRequested()

    implicitWidth: collapsed ? Theme.size.compactControlHeight + 2 * Theme.spacing.normal : expandedWidth
    color: Theme.colors.surface

    ColumnLayout {
        anchors.fill: parent
        anchors.margins: Theme.spacing.normal
        spacing: Theme.spacing.small

        RowLayout {
            Layout.fillWidth: true
            Layout.bottomMargin: Theme.spacing.normal

            Label {
                visible: !root.collapsed
                text: "Maestro"
                color: Theme.colors.text
                font.pixelSize: Theme.fontSize.large
                font.bold: true
                Layout.fillWidth: true
            }

            AmplifyButton {
                variant: AmplifyButton.Variant.Ghost
                display: AbstractButton.IconOnly
                text: root.collapsed ? qsTr("Expand sidebar") : qsTr("Collapse sidebar")
                icon.source: Icons.sidebar
                implicitWidth: Theme.size.compactControlHeight
                implicitHeight: Theme.size.compactControlHeight
                radius: Theme.radius.small
                ToolTip.visible: hovered
                ToolTip.text: text
                onClicked: root.collapsed = !root.collapsed
            }
        }

        AmplifyNavButton {
            text: qsTr("Playlist")
            icon.source: Icons.playlist
            iconOnly: root.collapsed
            active: root.vm.currentPage === "playlist"
            Layout.fillWidth: true
            onClicked: root.vm.navigate("playlist")
        }

        AmplifyNavButton {
            text: qsTr("Settings")
            icon.source: Icons.settings
            iconOnly: root.collapsed
            active: root.vm.currentPage === "settings"
            Layout.fillWidth: true
            onClicked: root.vm.navigate("settings")
        }

        AmplifyNavButton {
            text: qsTr("Debug")
            icon.source: Icons.settings
            iconOnly: root.collapsed
            active: root.vm.currentPage === "debug"
            Layout.fillWidth: true
            onClicked: root.vm.navigate("debug")
        }

        RowLayout {
            Layout.fillWidth: true
            Layout.topMargin: Theme.spacing.large

            Label {
                visible: !root.collapsed
                text: qsTr("Amps")
                color: Theme.colors.textSubtle
                font.pixelSize: Theme.fontSize.small
                font.capitalization: Font.AllUppercase
                Layout.fillWidth: true
            }

            AmplifyButton {
                variant: AmplifyButton.Variant.Ghost
                display: AbstractButton.IconOnly
                text: qsTr("Add amp")
                icon.source: Icons.plus
                implicitWidth: Theme.size.compactControlHeight
                implicitHeight: Theme.size.compactControlHeight
                radius: Theme.radius.small
                ToolTip.visible: hovered
                ToolTip.text: text
                onClicked: root.addAmpRequested()
            }
        }

        Label {
            visible: ampList.count === 0 && !root.collapsed
            text: qsTr("No amps yet. Add one with +.")
            color: Theme.colors.textSubtle
            font.pixelSize: Theme.fontSize.small
            wrapMode: Text.WordWrap
            Layout.fillWidth: true
        }

        ListView {
            id: ampList
            clip: true
            spacing: 2
            model: root.vm.amps
            Layout.fillWidth: true
            Layout.fillHeight: true

            delegate: AmpListItem {
                required property var item

                width: ListView.view.width
                name: item.name
                ip: item.ip
                online: item.isOnline
                compact: root.collapsed
                selected: root.vm.currentPage === "tuning" && root.vm.selectedAmpIp === item.ip
                onClicked: root.vm.selectAmp(item.ip)
            }
        }
    }
}
