using System.Windows.Input;
using Avalonia.Media;
using ReactiveUI;
using YALCY.Integrations.Hue;

namespace YALCY.ViewModels;

public partial class MainWindowViewModel
{
    private ICommand? _resetHuePodColorsCommand;

    public ICommand ResetHuePodColorsCommand =>
        _resetHuePodColorsCommand ??= ReactiveCommand.Create(ResetHuePodColors);

    public Color HueBlueColor
    {
        get => HuePodToColor(HueColorSettings.BlueHex);
        set => SetHuePodColors(value, HueRedColor, HueGreenColor, HueYellowColor, nameof(HueBlueColor));
    }

    public Color HueRedColor
    {
        get => HuePodToColor(HueColorSettings.RedHex);
        set => SetHuePodColors(HueBlueColor, value, HueGreenColor, HueYellowColor, nameof(HueRedColor));
    }

    public Color HueGreenColor
    {
        get => HuePodToColor(HueColorSettings.GreenHex);
        set => SetHuePodColors(HueBlueColor, HueRedColor, value, HueYellowColor, nameof(HueGreenColor));
    }

    public Color HueYellowColor
    {
        get => HuePodToColor(HueColorSettings.YellowHex);
        set => SetHuePodColors(HueBlueColor, HueRedColor, HueGreenColor, value, nameof(HueYellowColor));
    }

    private void SetHuePodColors(Color blue, Color red, Color green, Color yellow, string changedProperty)
    {
        HueColorSettings.Apply(HuePodToHex(blue), HuePodToHex(red), HuePodToHex(green), HuePodToHex(yellow));
        this.RaisePropertyChanged(changedProperty);
    }

    private void ResetHuePodColors()
    {
        HueColorSettings.Reset();
        this.RaisePropertyChanged(nameof(HueBlueColor));
        this.RaisePropertyChanged(nameof(HueRedColor));
        this.RaisePropertyChanged(nameof(HueGreenColor));
        this.RaisePropertyChanged(nameof(HueYellowColor));
    }

    private static Color HuePodToColor(string hex) => Color.Parse("#" + hex);

    private static string HuePodToHex(Color color) => $"{color.R:X2}{color.G:X2}{color.B:X2}";
}
