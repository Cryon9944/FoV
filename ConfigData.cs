using IronPython.Hosting;
using Newtonsoft.Json.Linq;
using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace CVI
{

    public class LogSettings
    {
        public string Filename { get; set; }
        public bool AppendEmpty { get; set; }
    }
    public class Filenames
    {
        public string Weights { get; set; }
        public string Python { get; set; }
        public string Translate { get; set; }
        public string Colors { get; set; }
        public string ModelConfig { get; set; }

    }
    public sealed class ConfigData
    {
        // Статический экземпляр, инициализируемый сразу
        private static readonly ConfigData _instance = new ConfigData();
        public static ConfigData Instance => _instance;

        // Свойства конфига
        public string ModelName { get; private set; }
        public string ModelsDirectory { get; private set; }
        public Filenames Filenames { get; private set; }
        public LogSettings LogSettings { get; private set; }
        public string ModelsExtension { get; private set; }
        public string GetConfigName { get; private set; }
        public bool DetailedLogging { get; private set; }
        public string WeightsFilePath { get; private set; }
        public  string ModelsDirectoryPath { get; private set; }
        public  string LogFilePath { get; private set; }
        public  string ConfigFilePath { get; private set; }
        public  string TranslateFilePath { get; private set; }
        public  string ColorsFilePath { get; private set; }
        public string PythonFilePath { get; private set; }
        public int ModelCalling_ms
        {
            get => _modelCalling_ms; private set
            {
                if (_modelCalling_ms != value)
                {
                    _modelCalling_ms = value;
                    ConfigChanged?.Invoke(this, EventArgs.Empty);
                }
            }
        }
        public event EventHandler ConfigChanged;
        private int _modelCalling_ms;
        public const string CONFIG_NAME = "main_config.json";

        static ConfigData()
        {
            if (!File.Exists(CONFIG_NAME))
            {
                throw new FileNotFoundException("Конфиг не найден!");
            }
        }

        // Приватный конструктор
        private ConfigData()
        {
            LoadConfig();
        }

        private void LoadConfig()
        {
            try
            {
                GetConfigName = CONFIG_NAME;
                var json = File.ReadAllText(CONFIG_NAME);
                var config = JObject.Parse(json);
                
                ModelName = config["model_name"]?.ToString();
                ModelCalling_ms = config["frame_rate_detection_ms"]?.ToObject<int>() ?? 100; // раз в сколько сек отправлять на разметку в питон         
                LogSettings = new LogSettings
                {
                    Filename = config["log_settings"]?["filename"]?.ToString(),
                    AppendEmpty = config["log_settings"]?["append_empty"]?.ToObject<bool>() ?? false
                };
                ModelsDirectory = config["model_folder"]?.ToString();
                ModelsExtension = config["models_extension"]?.ToString();
                DetailedLogging = config["detailed_python_logging"]?.ToObject<bool>() ?? false;
                Filenames = new Filenames
                {
                    Weights = config["filenames"]["weights"]?.ToString(),
                    Python = config["filenames"]["python_main"]?.ToString(),
                    Translate = config["filenames"]["translate"]?.ToString(),
                    Colors = config["filenames"]["color"]?.ToString(),
                    ModelConfig = config["filenames"]["model_config"]?.ToString(),
                };

                WeightsFilePath = Path.Combine(Application.StartupPath, Filenames.Weights);
                ModelsDirectoryPath = Path.Combine(Application.StartupPath, ModelsDirectory);
                LogFilePath = Path.Combine(Application.StartupPath, LogSettings.Filename);
                ConfigFilePath = Path.Combine(Application.StartupPath, CONFIG_NAME);
                TranslateFilePath = Path.Combine(Application.StartupPath, Filenames.Translate);
                ColorsFilePath = Path.Combine(Application.StartupPath, Filenames.Colors);
                PythonFilePath = Path.Combine(Application.StartupPath, Filenames.Python);

            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка загрузки конфига: {ex.Message}");
                throw ex;    
            }
        }

        public void Reload()
        {
            LoadConfig();
        }
        public void UpdateConfigValue<T>(string jsonPath, T newValue, Action<T> updateProperty = null)
        {
            try
            {
                var json = File.ReadAllText(CONFIG_NAME);
                var config = JObject.Parse(json);
                var pathParts = jsonPath.Split('.');
                JToken current = config;

                for (int i = 0; i < pathParts.Length - 1; i++)
                {
                    current = current[pathParts[i]] ?? (current[pathParts[i]] = new JObject());
                }

                current[pathParts[pathParts.Length - 1]] = new JValue(newValue);
                File.WriteAllText(CONFIG_NAME, config.ToString());
                updateProperty?.Invoke(newValue);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка: {ex.Message}");
                throw;
            }
        }

        public void UpdateModelCallingRate(int newFreq)
        {
            UpdateConfigValue("frame_rate_detection_ms", newFreq, value => ModelCalling_ms = value);
        }

        public void UpdateModelName(string newModelName)
        {
            UpdateConfigValue("model_name", newModelName, value => ModelName = value);
        }

        public void UpdateLogAppendEmpty(bool newAppendEmptyValue)
        {
            UpdateConfigValue("log_settings.append_empty", newAppendEmptyValue,
                             value => LogSettings.AppendEmpty = value);
        }
        public void UpdateDetailedLogging(bool newDetailedLogging)
        {
            UpdateConfigValue("detailed_python_logging", newDetailedLogging,
                             value => DetailedLogging = value);
        }
    }
}