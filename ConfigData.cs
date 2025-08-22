using Newtonsoft.Json.Linq;
using System;
using System.IO;

namespace CVI
{
    public class LogSettings
    {
        public string Filename { get; set; }
        public bool AppendEmpty { get; set; }
    }
    public sealed class ConfigData
    {
        // Статический экземпляр, инициализируемый сразу
        private static readonly ConfigData _instance = new ConfigData();
        public static ConfigData Instance => _instance;

        // Свойства конфига
        public string ModelName { get; private set; }
        public string ModelsDirectory { get; private set; }
        public LogSettings LogSettings { get; private set; }
        public string ModelsExtension { get; private set; }
        public string WeightsFilename { get; private set; }
        public string PythonFilename { get; private set; }        
        public int DrawUpdate_ms { get; private set ; }
        public string TranslateFilename { get; private set; }

        public string GetConfigName { get; private set; }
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
        public const string CONFIG_NAME = "config.json";
        public event EventHandler ConfigChanged;
        private int _modelCalling_ms;
        // Явный статический конструктор для дополнительного контроля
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
                ModelsDirectory = config["model_folder"]?.ToString();
                LogSettings = new LogSettings
                {
                    Filename = config["log_settings"]?["filename"]?.ToString(),
                    AppendEmpty = config["log_settings"]?["append_empty"]?.ToObject<bool>() ?? false
                };
                ModelsExtension = config["models_extension"]?.ToString();
                WeightsFilename = config["weights_filename"]?.ToString();
                PythonFilename = config["python_filename"]?.ToString();
                ModelCalling_ms = config["frame_rate_detection_ms"]?.ToObject<int>() ?? 100; // раз в сколько сек отправлять на разметку в питон
                DrawUpdate_ms = config["drawing_update_ms"]?.ToObject<int>() ?? 20; // это fps= 1000/n, где n -этот параметр обновления разметки
                TranslateFilename = config["translate_filename"]?.ToString();
                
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
        public void UpdateDrawing(int newDrawing_ms)
        {
            UpdateConfigValue("drawing_update_ms", newDrawing_ms,
                             value => DrawUpdate_ms = value);
        }

    }
}