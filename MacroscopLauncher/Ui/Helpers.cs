using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace MacroscopLauncher.Ui;

public static class Helpers
{
    public static readonly IValueConverter ProbeBrush = new FuncValueConverter<ProbeState, IBrush>(s => s switch
    {
        ProbeState.Ok => new SolidColorBrush(Color.Parse("#3FB950")),
        ProbeState.Fail => new SolidColorBrush(Color.Parse("#F85149")),
        ProbeState.Checking => new SolidColorBrush(Color.Parse("#4C8BF5")),
        _ => new SolidColorBrush(Color.Parse("#3A3A3A"))
    });
}