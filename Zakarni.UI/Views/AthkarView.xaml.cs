using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Zakarni.UI.ViewModels;

namespace Zakarni.UI.Views;

public sealed partial class AthkarView : UserControl
{
    public AthkarViewModel ViewModel { get; } = App.Services.GetRequiredService<AthkarViewModel>();

    public AthkarView()
    {
        InitializeComponent();
        (ViewModel.Tab == 0 ? MorningTab : EveningTab).IsChecked = true;
        ViewModel.PropertyChanged += (_, _) => NameCounter();
        NameCounter();
    }

    public Visibility IsAfterPrayer(int tab) => tab == 2 ? Visibility.Visible : Visibility.Collapsed;

    public Visibility Not(bool value) => value ? Visibility.Collapsed : Visibility.Visible;

    public void Refresh()
    {
        ViewModel.Refresh();
        Bindings.Update();
    }

    private void OnTab(object sender, RoutedEventArgs e) => ViewModel.Tab = int.Parse((string)((FrameworkElement)sender).Tag);

    private void NameCounter() => AutomationProperties.SetName(CountButton,
        ViewModel.IsDone ? Loc.T("اكتمل الذكر", "Thikr complete") : $"{Loc.T("عدّ مرة", "Count one")}, {ViewModel.Count} {ViewModel.CountLabel}");
}
