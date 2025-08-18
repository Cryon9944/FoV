using Emgu.CV;
using Emgu.CV.Ocl;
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
        private  string WEIGHTS_FILE_NAME;
        private  string MODELS_DIRECTORY;
        private  string MODELS_EXTENSION;
        private  string LOG_FILE_NAME;
        private  string ModelName;

        // Полные пути к файлам
        private readonly string WeightsFilePath;
        private readonly string ModelsDirectoryPath;
        private readonly string LogFilePath;


        // Таймер для обновления
        private Timer updateTimer;

        public AdminPanelForm()
        {
            InitializeComponent();

            var config = ConfigData.Instance;
            WEIGHTS_FILE_NAME = config.WeightsFilename;
            MODELS_DIRECTORY = config.ModelsDirectory;
            MODELS_EXTENSION = config.ModelsExtension;
            LOG_FILE_NAME = config.LogSettings.Filename;
            ModelName = config.ModelName;
            // Инициализация путей
            WeightsFilePath = Path.Combine(Application.StartupPath, WEIGHTS_FILE_NAME);
            ModelsDirectoryPath = Path.Combine(Application.StartupPath, MODELS_DIRECTORY);
            LogFilePath = Path.Combine(Application.StartupPath, LOG_FILE_NAME);
            chkAppendEmpty.Checked = config.LogSettings.AppendEmpty;

            lbl_filenameweights.Text = WEIGHTS_FILE_NAME;
            lbl_logname.Text = LOG_FILE_NAME;
            InitializeComponents();
            InitializeTimer();
            
        }

        private void InitializeComponents()
        {
            LoadModelFilesToComboBox(comboBoxModels);
            LoadConfig();            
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
            comboBoxModels.Text = ModelName;
            //comboBoxModels.Text = string.IsNullOrWhiteSpace(ModelName)  ? ModelName : "Выберите модель";        // не работает чёт       
        }

        private void LoadModelFilesToComboBox(ComboBox comboBox)
        {
            if (!Directory.Exists(ModelsDirectoryPath))
            {
                ShowErrorMessage($"Папка '{MODELS_DIRECTORY}' не найдена: {ModelsDirectoryPath}");
                return;
            }

            var modelFiles = Directory.GetFiles(ModelsDirectoryPath, MODELS_EXTENSION)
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
                       
                var modelPath = Path.Combine(ModelsDirectoryPath, ModelName);
                fullmodelPath.Text = modelPath; 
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
                var config = ConfigData.Instance;

                config.UpdateModelName(comboBoxModels.SelectedItem?.ToString());
                ModelName = config.ModelName;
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

    private void chkAppendEmpty_CheckedChanged(object sender, EventArgs e)
        {
            ConfigData.Instance.UpdateLogAppendEmpty(chkAppendEmpty.Checked);
        }
    }
}