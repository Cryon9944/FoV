using Newtonsoft.Json;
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
        private const string CONFIG_NAME = "config.json";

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
            }
            catch (Exception ex)
            {
                // Запасные значения
                ModelName = "yoloLAST.pt";
                ModelsDirectory = "models";
                LogSettings = new LogSettings
                {
                    Filename = "log.json",
                    AppendEmpty = true
                };
                ModelsExtension = "*.pt";
                WeightsFilename = "weights.csv";
                PythonFilename = "Cotleta vision.py";

                Console.WriteLine($"Ошибка загрузки конфига: {ex.Message}");
            }
        }

        public void Reload()
        {
            LoadConfig();
        }

        public void UpdateModelName(string newModelName)
        {
            try
            {
                var json = File.ReadAllText(CONFIG_NAME);
                var config = JObject.Parse(json);

                config["model_name"] = newModelName;
                File.WriteAllText(CONFIG_NAME, config.ToString());
                ModelName = newModelName;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при обновлении имени модели: {ex.Message}");
                throw;
            }
        }

        public void UpdateLogAppendEmpty(bool newAppendEmptyValue)
        {
            try
            {
                var json = File.ReadAllText(CONFIG_NAME);
                var config = JObject.Parse(json);

                if (config["log_settings"] == null)
                {
                    config["log_settings"] = new JObject();
                }
                config["log_settings"]["append_empty"] = newAppendEmptyValue;
                File.WriteAllText(CONFIG_NAME, config.ToString(Formatting.Indented));
                LogSettings.AppendEmpty = newAppendEmptyValue;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при обновлении параметра лога: {ex.Message}");
                throw;
            }
        }
    }
}