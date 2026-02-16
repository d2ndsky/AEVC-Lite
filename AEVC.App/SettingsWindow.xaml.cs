using System.Windows;
using AEVC.App.ViewModels;

namespace AEVC.App
{
    public partial class SettingsWindow : Window
    {
        private readonly AEVCViewModel _viewModel;

        public SettingsWindow(AEVCViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            DataContext = _viewModel;
            
            // Re-use the resource from MainWindow if needed, or ensure they are in App.xaml
            // For now, simple properties are enough as they are bound to the shared ViewModel.
        }

        private void Bind_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.BindHotkey();
        }

        private void BrowseGlobalProcess_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.BrowseProcess(isGlobal: true);
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
