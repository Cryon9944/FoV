using System;
using System.Diagnostics;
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
        private string CONFIG_FILE_NAME;
        private string TRANSLATE_FILE_NAME;
        private string COLORS_FILE_NAME;
        // Полные пути к файлам
        private readonly string WeightsFilePath;
        private readonly string ModelsDirectoryPath;
        private readonly string LogFilePath;
        private readonly string ConfigFilePath;
        private readonly string TranslateFilePath;
        private readonly string ColorsFilePath;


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
            CONFIG_FILE_NAME = config.GetConfigName;
            TRANSLATE_FILE_NAME = config.TranslateFilename;
            COLORS_FILE_NAME = config.ColorFilename;


            ModelName = config.ModelName;

            // Инициализация путей
            WeightsFilePath = Path.Combine(Application.StartupPath, WEIGHTS_FILE_NAME);
            ModelsDirectoryPath = Path.Combine(Application.StartupPath, MODELS_DIRECTORY);
            LogFilePath = Path.Combine(Application.StartupPath, LOG_FILE_NAME);
            ConfigFilePath = Path.Combine(Application.StartupPath, CONFIG_FILE_NAME);
            TranslateFilePath = Path.Combine(Application.StartupPath, TRANSLATE_FILE_NAME);
            ColorsFilePath = Path.Combine(Application.StartupPath, COLORS_FILE_NAME);

            //Вывод действительных значений с конфига
            chkAppendEmpty.Checked = config.LogSettings.AppendEmpty;
            chooseModelCall.Value = config.ModelCalling_ms;
            lbl_filenameweights.Text = WEIGHTS_FILE_NAME;
            lbl_logname.Text = LOG_FILE_NAME;
            lbl_config.Text = CONFIG_FILE_NAME;
            lbl_translate.Text = TRANSLATE_FILE_NAME;
            lbl_colorFilename.Text = COLORS_FILE_NAME;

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


        private void OpenFile(string filePath, string fileName)
        {
            if (File.Exists(filePath))
            {
                try
                {
                    Process.Start(new ProcessStartInfo(filePath) { UseShellExecute = true });
                }
                catch (Exception ex)
                {
                    ShowErrorMessage($"Ошибка при открытии файла: {ex.Message}");
                }
            }
            else
            {
                MessageBox.Show($"Файл {fileName} не найден!", "Ошибка",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        private void labelweights_Click(object sender, EventArgs e)
        {
            OpenFile(WeightsFilePath, WEIGHTS_FILE_NAME);            
        }

        private void labellog_Click(object sender, EventArgs e)
        {
            OpenFile(LogFilePath, LOG_FILE_NAME);            
        }
        private void lbl_config_Click(object sender, EventArgs e)
        {
            OpenFile(ConfigFilePath, CONFIG_FILE_NAME);
        }
        private void lbl_colorFilename_Click(object sender, EventArgs e)
        {
            OpenFile(ColorsFilePath, COLORS_FILE_NAME);
        }
        private void lbl_translate_Click(object sender, EventArgs e)
        {
            OpenFile(TranslateFilePath, TRANSLATE_FILE_NAME);            
        }
        private void chkAppendEmpty_CheckedChanged(object sender, EventArgs e)
        {
            ConfigData.Instance.UpdateLogAppendEmpty(chkAppendEmpty.Checked);
        }
        private void chooseModelCall_ValueChanged(object sender, EventArgs e)
        {
            ConfigData.Instance.UpdateModelCallingRate((int)chooseModelCall.Value);
        }

        
    }
}