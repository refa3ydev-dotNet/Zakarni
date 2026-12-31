using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Zakarni.Core.Models;
using Zakarni.UI.ViewModels;

namespace Zakarni.UI.Views;

public sealed partial class HabitsView : UserControl
{
    public TodoViewModel ViewModel { get; } = App.Services.GetRequiredService<TodoViewModel>();

    public HabitsView()
    {
        InitializeComponent();
        ViewModel.Tasks.CollectionChanged += (_, _) => ShowSummary();
        ShowSummary();
    }

    public static string Describe(string task, bool done) => $"{task}, {(done ? Loc.T("تمت", "done") : Loc.T("لم تتم", "not done"))}";

    public static string DescribeDelete(string task) => $"{Loc.T("حذف", "Delete")} {task}";

    public void Refresh()
    {
        Bindings.Update();
        ShowSummary();
    }

    private void ShowSummary()
    {
        int total = ViewModel.Tasks.Count, done = ViewModel.Tasks.Count(t => t.IsCompleted);
        Summary.Text = total == 0
            ? Loc.T("اكتب أول عادة عايز تحافظ عليها.", "Add the first habit you want to keep.")
            : Loc.T($"أتممت {Loc.Number(done)} من {Loc.Number(total)}", $"{done} of {total} done");
    }

    private void OnToggle(object sender, RoutedEventArgs e) => ViewModel.ToggleTaskCommand.Execute(((FrameworkElement)sender).Tag as TodoItem);

    private void OnDelete(object sender, RoutedEventArgs e) => ViewModel.DeleteTaskCommand.Execute(((FrameworkElement)sender).Tag as TodoItem);

    private void OnAdd(object sender, RoutedEventArgs e) => ViewModel.AddTaskCommand.Execute(null);

    private void OnNewHabitKey(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == Windows.System.VirtualKey.Enter) ViewModel.AddTaskCommand.Execute(null);
    }
}
