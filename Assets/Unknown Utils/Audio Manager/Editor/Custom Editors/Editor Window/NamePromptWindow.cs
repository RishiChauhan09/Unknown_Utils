using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Unknown.Manager.AudioManager {

    public class NamePromptWindow : EditorWindow {

        private Action<string> onConfirm;
        private Func<string, string> validator; // returns error message or null
        private TextField nameField;
        private Label errorLabel;

        public static void Show(string title, string message, Func<string, string> validator, Action<string> onConfirm) {
            NamePromptWindow window = CreateInstance<NamePromptWindow>();
            window.titleContent = new GUIContent(title);
            window.validator = validator;
            window.onConfirm = onConfirm;
            window.BuildUI(message);

            // open near the mouse
            Vector2 mouse = GUIUtility.GUIToScreenPoint(Event.current != null ? Event.current.mousePosition : Vector2.zero);
            window.position = new Rect(mouse.x, mouse.y, 300, 110);
            window.minSize = window.maxSize = new Vector2(300, 110);

            window.ShowModalUtility();
        }

        private void BuildUI(string message) {
            var root = rootVisualElement;
            root.style.paddingLeft = root.style.paddingRight = 10;
            root.style.paddingTop = root.style.paddingBottom = 10;

            root.Add(new Label(message));

            nameField = new TextField();
            nameField.style.marginTop = 4;
            root.Add(nameField);

            errorLabel = new Label();
            errorLabel.style.color = new Color(1f, 0.4f, 0.4f);
            root.Add(errorLabel);

            var buttons = new VisualElement { style = { flexDirection = FlexDirection.Row, justifyContent = Justify.FlexEnd, marginTop = 6 } };
            buttons.Add(new Button(Close) { text = "Cancel" });
            buttons.Add(new Button(Confirm) { text = "Create" });
            root.Add(buttons);

            // Enter confirms, Escape cancels
            root.RegisterCallback<KeyDownEvent>(evt => {
                if(evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter) Confirm();
                else if(evt.keyCode == KeyCode.Escape) Close();
            });

            nameField.schedule.Execute(() => nameField.Focus());
        }

        private void Confirm() {
            string value = nameField.value.Trim();
            string error = validator?.Invoke(value);

            if(!string.IsNullOrEmpty(error)) {
                errorLabel.text = error;
                return;
            }

            Close();
            onConfirm?.Invoke(value);
        }
    }
}