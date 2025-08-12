using System.Windows;
using ChatGPT5Client.WPF.ViewModels;

namespace ChatGPT5Client.WPF.Views;

public partial class DebugWindow : Window
{
    public DebugWindow(DebugViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}