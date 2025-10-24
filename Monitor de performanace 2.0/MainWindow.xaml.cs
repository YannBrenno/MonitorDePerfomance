using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Timers;
using System.Windows;
using Microsoft.Extensions.Configuration;
using System.Threading.Tasks;

namespace MemoryMonitorApp
{
    public partial class MainWindow : Window
    {
        private System.Timers.Timer? _timer;
        private string[] _processNames = Array.Empty<string>();
        private PerformanceCounter[]? _cpuCounters; 
        private string _logFilePath = string.Empty; // Caminho do arquivo de log
        private bool _isPaused; 

        public MainWindow()
        {
            InitializeComponent();
            LoadConfiguration();
        }

        private void LoadConfiguration()
        {
            var builder = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);

            var configuration = builder.Build();
            _processNames = configuration.GetSection("ProcessNames").Get<string[]>() ?? Array.Empty<string>();
            _logFilePath = configuration["LogFilePath"] ?? string.Empty;
        }

        private async void ToggleButton_Click(object sender, RoutedEventArgs e)
        {
           
            LoadConfiguration();

            if (ToggleButton.Content.ToString() == "Iniciar Monitoramento")
            {
                ToggleButton.IsEnabled = false;

                if (!ValidateConfiguration())
                {
                    ToggleButton.IsEnabled = true; 
                    return;
                }

               
                File.WriteAllText(_logFilePath, "processo;memoria;cpu;data\n");

                InitializeCpuCounters();

                _timer = new System.Timers.Timer(1000);
                _timer.Elapsed += MonitorUsage;
                _timer.AutoReset = true;
                _timer.Start();

                ToggleButton.Content = "Parar Monitoramento";
                await Task.Delay(3000);
                ToggleButton.IsEnabled = true;
            }
            else
            {
                StopMonitoring();
            }
        }

        private bool ValidateConfiguration()
        {
            if (_processNames.Length == 0)
            {
                MessageBox.Show("Nomes dos processos não definidos no arquivo de configuração.");
                return false;
            }

            if (string.IsNullOrEmpty(_logFilePath))
            {
                MessageBox.Show("Caminho do arquivo de log não definido no arquivo de configuração.");
                return false;
            }

            
            if (string.IsNullOrWhiteSpace(_logFilePath))
            {
                MessageBox.Show("Caminho do arquivo de log não pode ser vazio ou nulo.");
                return false;
            }

           
            string? logDirectory = Path.GetDirectoryName(_logFilePath); 

            if (logDirectory == null || !Directory.Exists(logDirectory))
            {
                MessageBox.Show("O diretório do arquivo de log não existe. Verifique a configuração e tente novamente.");
                return false;
            }

            return true;

        }

        private void InitializeCpuCounters()
        {
            _cpuCounters = _processNames
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Select(name => new PerformanceCounter("Process", "% Processor Time", name, true))
                .ToArray();

            if (_cpuCounters.Length == 0)
            {
                MessageBox.Show("Nenhum contador de CPU foi inicializado. Verifique os nomes dos processos.");
            }
        }

        private void StopMonitoring()
        {
            _timer?.Stop();
            _timer = null; 
            ToggleButton.IsEnabled = true;
            ToggleButton.Content = "Iniciar Monitoramento"; 
        }

        private void MonitorUsage(object? sender, ElapsedEventArgs e)
        {
            try
            {
                foreach (var processName in _processNames)
                {
                    var process = Process.GetProcessesByName(processName);
                    if (process.Length > 0)
                    {
                        long memoryUsed = process[0].PrivateMemorySize64;
                        double memoryUsageMB = memoryUsed / (1024 * 1024);

                        var cpuCounter = _cpuCounters?.FirstOrDefault(counter => counter.InstanceName == processName);
                        float cpuUsage = (cpuCounter != null) ? (cpuCounter.NextValue() / (100 * Environment.ProcessorCount)) : 0;

                        string timestamp = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");
                        string logEntry = $"{processName};{memoryUsageMB:F2}MB;CPU{cpuUsage:F2};{timestamp}";

                        Dispatcher.Invoke(() =>
                        {
                            MemoryUsageTextBox.AppendText(logEntry + "\n");
                            MemoryUsageTextBox.ScrollToEnd();
                        });

                       
                        File.AppendAllText(_logFilePath, logEntry + Environment.NewLine);
                    }
                }

                _isPaused = false; 
            }
            catch (Exception ex)
            {
                Dispatcher.Invoke(() =>
                {
                    _timer?.Stop();
                    _isPaused = true; 
                    MessageBox.Show($"Erro ao monitorar o uso de memória e CPU: {ex.Message}");
                    ResumeMonitoring(); 
                });
            }
        }

        public void ResumeMonitoring()
        {
            if (_isPaused)
            {
                _timer?.Start(); 
                _isPaused = false; 
            }
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            MemoryUsageTextBox.Clear(); 
        }

        private void OpenSettingsButton_Click(object sender, RoutedEventArgs e)
        {
            StopMonitoring(); 
            SettingsWindow settingsWindow = new SettingsWindow(this); 
            settingsWindow.Show();
        }
    }
}
