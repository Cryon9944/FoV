using Emgu.CV;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace CVI
{
    public partial class AdminPanelForm : Form
    {
        // Константы для имен файлов
        private const string CONFIG_FILE_NAME = "config.json";
        private const string WEIGHTS_FILE_NAME = "weights.csv";
        private const string MODELS_DIRECTORY = "models";
        private const string MODEL_FILE_EXTENSION = "*.pt";
        private const string LOG_FILE_NAME = "log.json";

        // Полные пути к файлам
        private readonly string ConfigFilePath;
        private readonly string WeightsFilePath;
        private readonly string ModelsDirectoryPath;
        private readonly string LogFilePath;


        // Таймер для обновления
        private Timer updateTimer;

        public AdminPanelForm()
        {
            InitializeComponent();

            // Инициализация путей
            ConfigFilePath = Path.Combine(Application.StartupPath, CONFIG_FILE_NAME);
            WeightsFilePath = Path.Combine(Application.StartupPath, WEIGHTS_FILE_NAME);
            ModelsDirectoryPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, MODELS_DIRECTORY);
            LogFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, LOG_FILE_NAME);
            ShowErrorMessage(AppDomain.CurrentDomain.BaseDirectory + "  |||||     " + Application.StartupPath);
            InitializeComponents();
            InitializeTimer();
        }

        private void InitializeComponents()
        {
            LoadModelFilesToComboBox(comboBoxModels);
            LoadConfig();
            labelweights.Text = WEIGHTS_FILE_NAME;
            UpdateModelLabel();
        }

        private void InitializeTimer()
        {
            updateTimer = new Timer
            {
                Interval = 5000 // 5 секунд
            };
            updateTimer.Tick += (sender, e) => UpdateModelLabel();
            updateTimer.Start();
        }

        private void LoadConfig()
        {
            try
            {
                if (File.Exists(ConfigFilePath))
                {
                    var json = File.ReadAllText(ConfigFilePath);
                    var config = JsonConvert.DeserializeObject<dynamic>(json);

                    comboBoxModels.Text = config?.model_name != null
                        ? config.model_name.ToString()
                        : "Выберите модель";
                }
                else
                {
                    comboBoxModels.Text = "Конфиг не найден";
                }
            }
            catch (Exception ex)
            {
                comboBoxModels.Text = "Ошибка загрузки";
                ShowErrorMessage($"Ошибка при загрузке конфига: {ex.Message}");
            }
        }

        private void LoadModelFilesToComboBox(ComboBox comboBox)
        {
            if (!Directory.Exists(ModelsDirectoryPath))
            {
                ShowErrorMessage($"Папка '{MODELS_DIRECTORY}' не найдена: {ModelsDirectoryPath}");
                return;
            }

            var modelFiles = Directory.GetFiles(ModelsDirectoryPath, MODEL_FILE_EXTENSION)
                                    .Select(Path.GetFileName)
                                    .ToArray();

            UpdateComboBox(comboBox, modelFiles);
            LogModelFilesLoaded(modelFiles);
        }

        private void UpdateComboBox(ComboBox comboBox, string[] items)
        {
            if (comboBox.InvokeRequired)
            {
                comboBox.Invoke((MethodInvoker)(() => UpdateComboBoxItems(comboBox, items)));
            }
            else
            {
                UpdateComboBoxItems(comboBox, items);
            }
        }

        private void UpdateComboBoxItems(ComboBox comboBox, string[] items)
        {
            comboBox.Items.Clear();
            comboBox.Items.AddRange(items);
        }

        private void LogModelFilesLoaded(string[] files)
        {
            Debug.WriteLine($"Загружено {files.Length} файлов: {string.Join(", ", files)}");
        }

        private void UpdateModelLabel()
        {
            try
            {
                if (File.Exists(ConfigFilePath))
                {
                    var json = File.ReadAllText(ConfigFilePath);
                    var config = JsonConvert.DeserializeObject<dynamic>(json);

                    if (config?.model_name != null)
                    {
                        var modelPath = Path.Combine(ModelsDirectoryPath, config.model_name.ToString());
                        fullmodelPath.Text = modelPath;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка при обновлении метки модели: {ex.Message}");
            }
        }

        private void SaveSelectedModelToConfig()
        {
            try
            {
                var config = File.Exists(ConfigFilePath)
                    ? JsonConvert.DeserializeObject<dynamic>(File.ReadAllText(ConfigFilePath))
                    : new JObject();

                config.model_name = comboBoxModels.SelectedItem?.ToString();
                File.WriteAllText(ConfigFilePath, JsonConvert.SerializeObject(config, Formatting.Indented));
            }
            catch (Exception ex)
            {
                ShowErrorMessage($"Ошибка сохранения модели: {ex.Message}");
            }
        }

        private void ShowErrorMessage(string message)
        {
            MessageBox.Show(message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private void comboBoxModels_SelectedIndexChanged(object sender, EventArgs e)
        {
            SaveSelectedModelToConfig();
        }

        

        private void labelweights_Click(object sender, EventArgs e)
        {
            if (File.Exists(WeightsFilePath))
            {
                try
                {
                    Process.Start(new ProcessStartInfo(WeightsFilePath) { UseShellExecute = true });
                }
                catch (Exception ex)
                {
                    ShowErrorMessage($"Ошибка при открытии файла: {ex.Message}");
                }
            }
            else
            {
                MessageBox.Show($"Файл {WEIGHTS_FILE_NAME} не найден!", "Ошибка",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void labellog_Click(object sender, EventArgs e)
        {
            if (File.Exists(LogFilePath))
            {
                try
                {
                    Process.Start(new ProcessStartInfo(LogFilePath) { UseShellExecute = true });
                }
                catch (Exception ex)
                {
                    ShowErrorMessage($"Ошибка при открытии файла: {ex.Message}");
                }
            }
            else
            {
                MessageBox.Show($"Файл {LOG_FILE_NAME} не найден!", "Ошибка",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}