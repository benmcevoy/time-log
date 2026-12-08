using Avalonia.Controls;
using Avalonia.Input;
using AvaloniaEdit;

namespace TimeLog.Commands
{
    public class InsertDateTime : Command
    {
        private readonly State _state;

        public InsertDateTime(State state) : base(state) => _state = state;

        public override void Execute(object? parameter)
        {
            InsertText(_state.TextBox, $"{DateTime.Now.ToLongDateString()} {DateTime.Now.ToLongTimeString()}");
        }

        private static void InsertText(TextEditor textBox, string text)
        {
            textBox.SelectedText = text;
            textBox.TextArea.ClearSelection();
            textBox.CaretOffset += text.Length;
        }

        public override string Name { get; } = "Insert date";

        public override KeyBinding[] ApplicationInputBindings() =>
        [
            new KeyBinding {Command = this, Gesture = KeyGesture.Parse("F5")}
        ];

        public override string ContextMenuParentName { get; } = "Insert";

        public override MenuItem ContextMenuItem
        {
            get => new() { Header = "Date and time", Command = this, InputGesture = KeyGesture.Parse("F5")};
        }
    }
}
