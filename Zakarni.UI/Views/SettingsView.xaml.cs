using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Zakarni.UI.ViewModels;

namespace Zakarni.UI.Views;

public sealed partial class SettingsView : UserControl
{
    public SettingsViewModel ViewModel { get; } = App.Services.GetRequiredService<SettingsViewModel>();

    public SettingsView()
    {
        InitializeComponent();
        ViewModel.PropertyChanged += (_, _) => SavedNote.Text = "";
    }

    public void Refresh()
    {
        Bindings.Update();
        RedrawSelections(Body);
    }

    /// <summary>A ComboBox keeps showing its selected item's old text until it is selected again.</summary>
    private static void RedrawSelections(Panel panel)
    {
        foreach (var child in panel.Children)
        {
            if (child is Panel inner) RedrawSelections(inner);
            if (child is not ComboBox box) continue;
            int selected = box.SelectedIndex;
            box.SelectedIndex = -1;
            box.SelectedIndex = selected;
        }
    }

    private void OnSave(object sender, RoutedEventArgs e)
    {
        ViewModel.Save();
        App.ApplySettings();
        SavedNote.Text = Loc.T("تم الحفظ", "Saved");
    }
}
