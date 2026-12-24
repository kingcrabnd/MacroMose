using System.Windows;
using MacroMose.App.ViewModels;

namespace MacroMose.App.Views;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
