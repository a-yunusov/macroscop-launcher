using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace MacroscopLauncher.Views;

public partial class ConfirmWindow : Window
{
    public ConfirmWindow() => InitializeComponent();

    public static Task<bool> ShowAsync(Window owner, string title, string text, string ok, string cancel)
    {
        var w = new ConfirmWindow();
        w.TitleText.Text = title.ToUpperInvariant();
        w.MessageText.Text = text;
        w.OkButton.Content = ok;
        w.CancelButton.Content = cancel;
        return w.ShowDialog<bool>(owner);
    }

    private void Caption_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) BeginMoveDrag(e);
    }

    private void Yes_Click(object? sender, RoutedEventArgs e) => Close(true);
    private void No_Click(object? sender, RoutedEventArgs e) => Close(false);
}