using Microsoft.Extensions.Configuration;
using Newtonsoft.Json.Linq; 
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;

namespace MemoryMonitorApp
{
    public partial class SettingsWindow : Window
    {
        private MainWindow _mainWindow; 
        private IConfiguration _configuration;

        public SettingsWindow(MainWindow mainWindow) 
        {
            InitializeComponent();
            _mainWindow = mainWindow ?? throw new ArgumentNullException(nameof(mainWindow)); 

           
            var builder = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
            _configuration = builder.Build(); 

            LoadConfiguration();
        }

        private void LoadConfiguration()
        {
           
            LoginTextBox.Text = _configuration["LogFilePath"] ?? string.Empty; 
            string[] processNames = _configuration.GetSection("ProcessNames").Get<string[]>() ?? Array.Empty<string>();
            ProcessNamesTextBox.Text = string.Join(", ", processNames);
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
          
            string logFilePath = LoginTextBox.Text; 
            string processNamesInput = ProcessNamesTextBox.Text;

            
            var jsonFilePath = Path.Combine(Directory.GetCurrentDirectory(), "appsettings.json");
            var json = File.ReadAllText(jsonFilePath);
            dynamic jsonObj = Newtonsoft.Json.JsonConvert.DeserializeObject(json) ?? throw new InvalidOperationException("Falha ao ler o arquivo JSON.");

           
            jsonObj["LogFilePath"] = logFilePath; 

            
            var processNames = processNamesInput
                .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(p => p.Trim())
                .ToList();

            if (processNames.Any())
            {
               
                if (jsonObj["ProcessNames"] is JArray currentProcessNames)
                {
                    
                    var existingProcessNames = currentProcessNames.ToObject<List<string>>() ?? new List<string>();
                    existingProcessNames.Clear(); 
                    existingProcessNames.AddRange(processNames);
                    jsonObj["ProcessNames"] = new JArray(existingProcessNames.Distinct()); 
                }
                else
                {
                    
                    jsonObj["ProcessNames"] = new JArray(processNames);
                }
            }
            else
            {
                
                ((IDictionary<string, object>)jsonObj).Remove("ProcessNames");
            }

           
            File.WriteAllText(jsonFilePath, Newtonsoft.Json.JsonConvert.SerializeObject(jsonObj, Newtonsoft.Json.Formatting.Indented));

          
            LoadConfiguration();

            MessageBox.Show("Configurações salvas com sucesso.");
            this.Close(); 
        }

      
        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            _mainWindow.ResumeMonitoring(); 
        }
    }
}
