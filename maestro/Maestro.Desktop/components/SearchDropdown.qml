import QtQuick
import QtQuick.Controls.Basic
import QtQuick.Controls.impl
import QtQuick.Layouts
import Amplify

TextField {
    id: root

    required property var search
    required property var playlist

    readonly property int searchDebounceMs: 300
    readonly property int maxResultsHeight: 320

    placeholderText: qsTr("Search Spotify for songs or artists")
    enabled: search.isSpotifyConnected
    implicitHeight: Theme.size.compactControlHeight
    leftPadding: searchIcon.x + searchIcon.width + Theme.spacing.small
    rightPadding: clearButton.width
    font.pixelSize: Theme.fontSize.normal
    color: Theme.colors.text

    background: Rectangle {
        radius: Theme.radius.round
        color: Theme.colors.surfaceHover
        border.color: root.activeFocus ? Theme.colors.text : Theme.colors.border
    }

    onTextChanged: {
        searchDebounce.restart()
        if (text.trim() === "")
            resultsPopup.close()
    }
    onPressed: {
        if (text.trim() !== "")
            resultsPopup.open()
    }

    Timer {
        id: searchDebounce
        interval: root.searchDebounceMs
        onTriggered: {
            root.search.search(root.text)
            if (root.text.trim() !== "")
                resultsPopup.open()
        }
    }

    IconImage {
        id: searchIcon
        x: Theme.spacing.normal
        anchors.verticalCenter: parent.verticalCenter
        source: Icons.search
        color: Theme.colors.textSubtle
        sourceSize.width: Theme.size.icon
        sourceSize.height: Theme.size.icon
    }

    AmplifyButton {
        id: clearButton
        visible: root.text !== ""
        anchors.right: parent.right
        anchors.verticalCenter: parent.verticalCenter
        variant: AmplifyButton.Variant.Ghost
        display: AbstractButton.IconOnly
        text: qsTr("Clear")
        icon.source: Icons.close
        implicitWidth: Theme.size.compactControlHeight
        implicitHeight: Theme.size.compactControlHeight
        radius: Theme.radius.round
        onClicked: root.clear()
    }

    Popup {
        id: resultsPopup
        y: root.height + Theme.spacing.small
        width: root.width
        padding: Theme.spacing.small
        closePolicy: Popup.CloseOnEscape | Popup.CloseOnPressOutsideParent

        background: Rectangle {
            radius: Theme.radius.normal
            color: Theme.colors.surface
            border.color: Theme.colors.border
        }

        contentItem: ColumnLayout {
            spacing: 0

            Label {
                visible: text !== ""
                text: root.search.isSearching ? qsTr("Searching…")
                    : !searchDebounce.running && results.count === 0 ? qsTr("No results")
                    : ""
                color: Theme.colors.textSubtle
                font.pixelSize: Theme.fontSize.normal
                padding: Theme.spacing.small
            }

            ListView {
                id: results
                clip: true
                model: root.search.results
                implicitHeight: Math.min(contentHeight, root.maxResultsHeight)
                Layout.fillWidth: true

                delegate: TrackRow {
                    id: result

                    required property var item

                    width: ListView.view.width
                    title: item.title
                    artist: item.artist
                    album: item.album
                    duration: item.duration
                    artSource: item.artUrl

                    AmplifyButton {
                        variant: AmplifyButton.Variant.Ghost
                        display: AbstractButton.IconOnly
                        checked: result.item.inPlaylist
                        text: checked ? qsTr("In playlist") : qsTr("Add to playlist")
                        icon.source: checked ? Icons.check : Icons.plus
                        implicitWidth: Theme.size.compactControlHeight
                        implicitHeight: Theme.size.compactControlHeight
                        radius: Theme.radius.small
                        onClicked: result.item.inPlaylist 
                            ? root.playlist.remove(result.item) 
                            : root.playlist.add(result.item)
                    }
                }
            }
        }
    }
}
