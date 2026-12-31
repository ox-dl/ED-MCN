using System.Windows;
using ED_MCN.ViewModels;

namespace ED_MCN.Views;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
