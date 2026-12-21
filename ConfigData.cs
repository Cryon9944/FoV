using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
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
    }

    public sealed class ConfigData
    {
        public static ConfigData Instance { get; } = new ConfigData();

        public string ModelName { get; private set; }
        public string ModelsDirectory { get; private set; }
        public Filenames Filenames { get; private set; }
        public LogSettings LogSettings { get; private set; }
        public string ModelsExtension { get; private set; }
        public string GetConfigName => "main_config.json";
        public bool DetailedLogging { get; private set; }
        public string WeightsFilePath { get; private set; }
        public string ModelsDirectoryPath { get; private set; }
        public string LogFilePath { get; private set; }
        public string ConfigFilePath { get; private set; }
        public string TranslateFilePath { get; private set; }
        public string ColorsFilePath { get; private set; }
        public event EventHandler ConfigChanged;

        private int _modelCallingMs;
        public int ModelCalling_ms
        {
            get => _modelCallingMs;
            private set
            {
                if (_modelCallingMs == value) return;
                _modelCallingMs = value;
                ConfigChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        private ConfigData()
        {
            ConfigFilePath = Path.Combine(Application.StartupPath, GetConfigName);
            var config = JObject.Parse(File.ReadAllText(ConfigFilePath));
            ModelName = (string)config["model_name"];
            ModelCalling_ms = (int?)config["frame_rate_detection_ms"] ?? 100;
            DetailedLogging = (bool?)config["detailed_python_logging"] ?? false;
            var log = config["log_settings"];
            LogSettings = new LogSettings
            {
                Filename = (string)log?["filename"],
                AppendEmpty = (bool?)log?["append_empty"] ?? false
            };
            var files = config["filenames"];
            Filenames = new Filenames
            {
                Weights = (string)files?["weights"],
                Python = (string)files?["python_main"],
                Translate = (string)files?["translate"],
                Colors = (string)files?["color"]
            };
            ModelsDirectory = (string)config["model_folder"];
            ModelsExtension = (string)config["models_extension"];
            WeightsFilePath = Path.Combine(Application.StartupPath, Filenames.Weights);
            ModelsDirectoryPath = Path.Combine(Application.StartupPath, ModelsDirectory);
            LogFilePath = Path.Combine(Application.StartupPath, LogSettings.Filename);
            TranslateFilePath = Path.Combine(Application.StartupPath, Filenames.Translate);
            ColorsFilePath = Path.Combine(Application.StartupPath, Filenames.Colors);
        }

        public void UpdateConfigValue<T>(string jsonPath, T value, Action<T> apply = null)
        {
            var config = JObject.Parse(File.ReadAllText(ConfigFilePath));
            var path = jsonPath.Split('.');
            JToken current = config;
            for (int i = 0; i < path.Length - 1; i++)
                current = current[path[i]] ?? (current[path[i]] = new JObject());
            current[path[path.Length - 1]] = new JValue(value);
            File.WriteAllText(ConfigFilePath, config.ToString(Formatting.Indented));
            apply?.Invoke(value);
        }

        public void UpdateModelCallingRate(int newFreq) =>
            UpdateConfigValue("frame_rate_detection_ms", newFreq, value => ModelCalling_ms = value);

        public void UpdateModelName(string newModelName) =>
            UpdateConfigValue("model_name", newModelName, value => ModelName = value);

        public void UpdateLogAppendEmpty(bool value) =>
            UpdateConfigValue("log_settings.append_empty", value, v => LogSettings.AppendEmpty = v);

        public void UpdateDetailedLogging(bool value) =>
            UpdateConfigValue("detailed_python_logging", value, v => DetailedLogging = v);
    }
}
