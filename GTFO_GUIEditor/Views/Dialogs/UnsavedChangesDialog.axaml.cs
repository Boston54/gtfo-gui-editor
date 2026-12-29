using Avalonia.Controls;
using Avalonia.Interactivity;

namespace GTFO_GUIEditor.Views.Dialogs;

public partial class UnsavedChangesDialog : Window
{
    public string Message { get; }

    public UnsavedChangesDialog() : this("You have unsaved changes. Save before closing?")
    {
    }

    public UnsavedChangesDialog(string message)
    {
        Message = message;
        DataContext = this;
        InitializeComponent();
    }

    private void Save_Click(object? sender, RoutedEventArgs e) => Close(true);
    private void Discard_Click(object? sender, RoutedEventArgs e) => Close(false);
    private void Cancel_Click(object? sender, RoutedEventArgs e) => Close(null);
}
