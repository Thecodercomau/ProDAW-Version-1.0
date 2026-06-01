using System.Windows;
using System.Windows.Controls;
using ProDAW.UI.ViewModels;

namespace ProDAW.UI;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel(App.Services);
        Loaded += MainWindow_Loaded;
    }

    private void MainWindow_Loaded(object? sender, RoutedEventArgs e)
    {
        var listBox = BrowserItemsListBox;
        if (listBox != null && listBox.Items.Count > 0)
        {
            listBox.SelectedIndex = 0;
            var item = listBox.ItemContainerGenerator?.ContainerFromIndex(0) as ListBoxItem;
            item?.Focus();
        }

        if (DataContext is MainViewModel vm)
        {
            vm.PropertyChanged += (s, args) =>
            {
                if (args.PropertyName == nameof(vm.SelectedBrowserItem))
                {
                    var lb = BrowserItemsListBox;
                    if (lb != null)
                    {
                        var sel = lb.SelectedItem;
                        if (sel != null)
                        {
                            lb.ScrollIntoView(sel);
                        }
                    }
                }
            };
            // visible runtime marker to confirm the window was built from latest code
            Title += $" - Updated {DateTime.Now:HH:mm:ss}";
            System.Diagnostics.Debug.WriteLine($"MainWindow loaded with DataContext: {vm.GetType().FullName}");
        }
    }
}
