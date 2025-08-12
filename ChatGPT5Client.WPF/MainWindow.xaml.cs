using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using ChatGPT5Client.WPF.ViewModels;
using System.Diagnostics;
using System;

namespace ChatGPT5Client.WPF;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        this.Loaded += MainWindow_Loaded;
    }
    
    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        // Debug output to check DataContext
        Console.WriteLine("=== MainWindow_Loaded ===");
        if (DataContext is MainWindowViewModel vm)
        {
            Console.WriteLine($"MainWindow DataContext set: {vm.GetType().Name}");
            Console.WriteLine($"CurrentConversation is null: {vm.CurrentConversation == null}");
            
            // Wire up the Loom visualization control
            if (vm.LoomViewModel != null && LoomVisualization != null)
            {
                vm.LoomViewModel.SetVisualizationControl(LoomVisualization);
            }
            
            // Subscribe to property changes for debugging
            vm.PropertyChanged += (s, args) =>
            {
                if (args.PropertyName == nameof(vm.CurrentConversation))
                {
                    Console.WriteLine($"CurrentConversation changed. Is null: {vm.CurrentConversation == null}");
                    if (vm.CurrentConversation != null)
                    {
                        Console.WriteLine($"SendMessageCommand is null: {vm.CurrentConversation.SendMessageCommand == null}");
                    }
                }
            };
        }
        else
        {
            Console.WriteLine("MainWindow DataContext is not MainWindowViewModel!");
        }
    }
    
    private void ConversationItem_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is Grid grid && 
            grid.DataContext is ConversationListItemViewModel conversation &&
            DataContext is MainWindowViewModel vm)
        {
            if (vm.IsMergeMode)
            {
                // In merge mode, add/remove from selection
                vm.AddToMergeCommand.Execute(conversation);
            }
            else
            {
                // Normal mode, load the conversation
                vm.LoadConversationCommand.Execute(conversation);
            }
        }
    }
    
}