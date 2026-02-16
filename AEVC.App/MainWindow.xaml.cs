using System;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using AEVC.App.ViewModels;
using Forms = System.Windows.Forms;

namespace AEVC.App
{
    public partial class MainWindow : Window
    {
        private readonly AEVCViewModel _viewModel;
        private Forms.NotifyIcon? _notifyIcon;

        public MainWindow()
        {
            InitializeComponent();
            _viewModel = new AEVCViewModel();
            DataContext = _viewModel;

            InitializeTrayIcon();
            this.StateChanged += MainWindow_StateChanged;
        }

        private void InitializeTrayIcon()
        {
            _notifyIcon = new Forms.NotifyIcon();
            
            try
            {
                var streamInfo = System.Windows.Application.GetResourceStream(new Uri("Resources/aevc_icon.ico", UriKind.Relative));
                if (streamInfo != null)
                {
                    _notifyIcon.Icon = new System.Drawing.Icon(streamInfo.Stream);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Tray Icon Error: {ex.Message}");
                _notifyIcon.Icon = System.Drawing.Icon.ExtractAssociatedIcon(System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName ?? "");
            }

            _notifyIcon.Visible = true;
            _notifyIcon.Text = "Ærakon Voice Commander";

            var contextMenu = new Forms.ContextMenuStrip();
            contextMenu.Items.Add("Restaurar", null, (s, e) => RestoreFromTray());
            contextMenu.Items.Add("-");
            contextMenu.Items.Add("Salir", null, (s, e) => System.Windows.Application.Current.Shutdown());

            _notifyIcon.ContextMenuStrip = contextMenu;
            _notifyIcon.DoubleClick += (s, e) => RestoreFromTray();
        }

        private void MainWindow_StateChanged(object? sender, EventArgs e)
        {
            if (this.WindowState == WindowState.Minimized && _viewModel.MinimizeToTray)
            {
                this.Hide();
            }
        }

        private void RestoreFromTray()
        {
            this.Show();
            this.WindowState = WindowState.Normal;
            this.Activate();
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            _notifyIcon?.Dispose();
            _viewModel?.Dispose();
            base.OnClosing(e);
        }

        private void Add_Click(object sender, RoutedEventArgs e) => _viewModel.AddCommand();
        private void Delete_Click(object sender, RoutedEventArgs e) => _viewModel.DeleteCommand();
        private void Save_Click(object sender, RoutedEventArgs e) => _viewModel.Save();
        private void Bind_Click(object sender, RoutedEventArgs e) 
        {
            _viewModel.BindHotkey();
            
            // Remove focus from button to prevent accidental re-triggering with Enter/Space
            if (sender is System.Windows.Controls.Button btn)
            {
                System.Windows.Input.Keyboard.ClearFocus();
                this.Focus();
            }
        }

        private void BrowseApp_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "Aplicaciones (*.exe)|*.exe|Todos los archivos (*.*)|*.*",
                Title = "Seleccionar Aplicación"
            };
            if (dialog.ShowDialog() == true)
            {
                if (_viewModel.SelectedCommand != null)
                {
                    _viewModel.SelectedCommand.AppPath = dialog.FileName;
                    _viewModel.Save();
                    _viewModel.ForceRefreshSelectedCommand();
                }
            }
        }

        private void AppPanel_DragOver(object sender, System.Windows.DragEventArgs e)
        {
            if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
            {
                string[] files = (string[])e.Data.GetData(System.Windows.DataFormats.FileDrop);
                if (files.Length > 0)
                {
                    string ext = System.IO.Path.GetExtension(files[0]).ToLower();
                    if (ext == ".exe" || ext == ".lnk")
                    {
                        e.Effects = System.Windows.DragDropEffects.Copy;
                        e.Handled = true;
                        return;
                    }
                }
            }
            e.Effects = System.Windows.DragDropEffects.None;
            e.Handled = true;
        }

        private void AppPanel_Drop(object sender, System.Windows.DragEventArgs e)
        {
            if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
            {
                string[] files = (string[])e.Data.GetData(System.Windows.DataFormats.FileDrop);
                if (files != null && files.Length > 0)
                {
                    string path = files[0];
                    string ext = System.IO.Path.GetExtension(path).ToLower();

                    if (ext == ".lnk")
                    {
                        path = ResolveShortcut(path);
                    }

                    if (System.IO.Path.GetExtension(path).ToLower() == ".exe")
                    {
                        if (_viewModel.SelectedCommand != null)
                        {
                            _viewModel.SelectedCommand.AppPath = path;
                            _viewModel.Save();
                            _viewModel.ForceRefreshSelectedCommand();
                        }
                    }
                }
            }
        }

        private string ResolveShortcut(string lnkPath)
        {
            try
            {
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                dynamic shell = Activator.CreateInstance(shellType);
                var shortcut = shell.CreateShortcut(lnkPath);
                return shortcut.TargetPath;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error resolving shortcut: {ex.Message}");
                return lnkPath;
            }
        }

        private void Import_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "Archivos YAML (*.yaml)|*.yaml",
                Title = "Importar Comandos"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    _viewModel.ImportCommands(dialog.FileName);
                    System.Windows.MessageBox.Show("Comandos importados con éxito.", "Importar", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    System.Windows.MessageBox.Show($"Error al importar: {ex.Message}", "Error", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                }
            }
        }

        private void Record_Click(object sender, RoutedEventArgs e) => _viewModel.ToggleMacroRecording();

        private void Settings_Click(object sender, RoutedEventArgs e)
        {
            var settingsWin = new SettingsWindow(_viewModel);
            settingsWin.Owner = this;
            settingsWin.ShowDialog();
        }

        private void Export_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Archivos YAML (*.yaml)|*.yaml",
                Title = "Exportar Comandos",
                FileName = "aevc_backup.yaml"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    _viewModel.ExportCommands(dialog.FileName);
                    System.Windows.MessageBox.Show("Comandos exportados con éxito.", "Exportar", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    System.Windows.MessageBox.Show($"Error al exportar: {ex.Message}", "Error", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                }
            }
        }
        private void BrowseCommandProcess_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.BrowseProcess(isGlobal: false);
        }
    }
}