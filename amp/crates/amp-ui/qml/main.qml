import QtQuick
import QtQuick.Layouts
import Amplify
import Amp

Window {
    id: window

    required property var backend

    readonly property var pages: [
        { title: qsTr("Now Playing"), icon: Icons.music, page: nowPlayingPage },
        { title: qsTr("Channel"), icon: Icons.channel, page: channelPage },
        { title: qsTr("Levels"), icon: Icons.volume, page: levelsPage },
        { title: qsTr("Equalizer"), icon: Icons.equalizer, page: equalizerPage }
    ]

    width: 1480; height: 320; visible: true
    title: "Amp"
    color: Theme.colors.background

    readonly property bool portraitDisplay: height > width
    readonly property int portraitRotation: 270
    readonly property int sleepDelayMsec: 10000
    property bool sleeping: false
    readonly property string language: backend.language

    onLanguageChanged: {
        Qt.uiLanguage = ""
        Qt.uiLanguage = language
    }

    Component { id: nowPlayingPage; NowPlayingPage { backend: window.backend } }
    Component { id: channelPage; ChannelPage { backend: window.backend } }
    Component { id: levelsPage; LevelsPage { backend: window.backend } }
    Component { id: equalizerPage; EqualizerPage { backend: window.backend } }

    Timer {
        interval: window.sleepDelayMsec
        running: !window.sleeping && !touch.active
        onTriggered: window.sleeping = true
    }

    Item {
        anchors.centerIn: parent
        width: window.portraitDisplay ? window.height : window.width
        height: window.portraitDisplay ? window.width : window.height
        rotation: window.portraitDisplay ? window.portraitRotation : 0

        RowLayout {
            anchors.fill: parent
            visible: !window.sleeping
            spacing: 0

            Sidebar {
                id: sidebar
                pages: window.pages
                Layout.fillHeight: true
            }

            ColumnLayout {
                spacing: 0
                Layout.fillWidth: true
                Layout.fillHeight: true

                TopBar {
                    backend: window.backend
                    onSleepRequested: window.sleeping = true
                    Layout.fillWidth: true
                }

                StackLayout {
                    currentIndex: sidebar.currentIndex
                    Layout.fillWidth: true
                    Layout.fillHeight: true

                    Repeater {
                        model: window.pages

                        Loader {
                            required property var modelData
                            sourceComponent: modelData.page
                        }
                    }
                }
            }
        }

        SleepPanel {
            anchors.fill: parent
            visible: window.sleeping
            backend: window.backend
            onWakeRequested: {
                sidebar.currentIndex = 0
                window.sleeping = false
            }
        }

        Item {
            anchors.fill: parent

            PointHandler { id: touch }
        }
    }
}
