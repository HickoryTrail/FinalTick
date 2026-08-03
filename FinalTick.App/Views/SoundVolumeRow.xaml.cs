using FinalTick.App.Models;
using FinalTick.App.Services;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace FinalTick.App.Views;

/// <summary>设置页中一种提示音的独立音量设置项。</summary>
public sealed partial class SoundVolumeRow : UserControl
{
    private CueKind _kind;
    private bool _loading;

    public SoundVolumeRow()
    {
        InitializeComponent();
    }

    public void Initialize(CueKind kind)
    {
        _kind = kind;
        _loading = true;
        VolumeSlider.Value = AppSettings.Current.GetVolume(kind) * 100;
        _loading = false;
        UpdateDisplay();
    }

    private void UpdateDisplay() => VolumeText.Text = $"音量 {VolumeSlider.Value:0}%";

    private void OnVolumeChanged(object sender, RangeBaseValueChangedEventArgs e)
    {
        if (_loading)
        {
            return;
        }

        AppSettings.Current.SetVolume(_kind, e.NewValue);
        AppSettings.Save();
        UpdateDisplay();
    }
}
