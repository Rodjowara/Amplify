import QtQuick
import QtQuick.Controls.Basic
import QtQuick.Layouts
import Amplify

RowLayout {
    id: root

    required property string text
    property bool isEditing: false

    signal save(string newText)

    spacing: Theme.spacing.small

    onTextChanged: cancelEdit()

    function startEdit() {
        inputField.text = text
        isEditing = true
        inputField.forceActiveFocus()
        inputField.selectAll()
    }

    function saveEdit() {
        if (!isEditing)
            return
        isEditing = false
        save(inputField.text)
    }

    function cancelEdit() {
        isEditing = false
    }

    Label {
        visible: !root.isEditing
        text: root.text
        color: Theme.colors.text
        font.pixelSize: Theme.fontSize.large
        font.bold: true
        elide: Text.ElideRight
        Layout.fillWidth: true
        Layout.maximumWidth: Math.ceil(implicitWidth)
    }

    TextField {
        id: inputField
        visible: root.isEditing
        implicitHeight: Theme.size.compactControlHeight
        Layout.fillWidth: true
        onEditingFinished: root.saveEdit()
        Keys.onEscapePressed: root.cancelEdit()
    }

    AmplifyButton {
        variant: AmplifyButton.Variant.Ghost
        display: AbstractButton.IconOnly
        text: root.isEditing ? qsTr("Save") : qsTr("Edit")
        icon.source: root.isEditing ? Icons.check : Icons.pencil
        implicitWidth: Theme.size.compactControlHeight
        implicitHeight: Theme.size.compactControlHeight
        radius: Theme.radius.small
        onClicked: root.isEditing ? root.saveEdit() : root.startEdit()
    }

    Item {
        visible: !root.isEditing
        Layout.fillWidth: true
    }
}
