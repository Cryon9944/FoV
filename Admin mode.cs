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
        private  string ModelName;
        // Полные пути к файлам
       
        ConfigData config;


        // Таймер для обновления
        private Timer updateTimer;

        public AdminPanelForm()
        {
            InitializeComponent();
            config = ConfigData.Instance;  
            ModelName = config.ModelName;

            //Вывод действительных значений с конфига
            chkAppendEmpty.Checked = config.LogSettings.AppendEmpty;
            chBox_detailedLogging.Checked = config.DetailedLogging;
            chooseModelCall.Value = config.ModelCalling_ms;
            lbl_filenameweights.Text = config.Filenames.Weights;
            lbl_logname.Text = config.LogSettings.Filename;
            lbl_config.Text = config.GetConfigName;
            lbl_translate.Text = config.Filenames.Translate;
            lbl_colorFilename.Text = config.Filenames.Colors;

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
            if (!Directory.Exists(config.ModelsDirectoryPath))
            {
                ShowErrorMessage($"Папка '{config.ModelsDirectory}' не найдена: {config.ModelsDirectoryPath}");
                return;
            }

            var modelFiles = Directory.GetFiles(config.ModelsDirectoryPath, config.ModelsExtension)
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
                       
                var modelPath = Path.Combine(config.ModelsDirectoryPath, ModelName);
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
            OpenFile(config.WeightsFilePath, config.Filenames.Weights);            
        }

        private void labellog_Click(object sender, EventArgs e)
        {
            OpenFile(config.LogFilePath, config.LogSettings.Filename);            
        }
        private void lbl_config_Click(object sender, EventArgs e)
        {
            OpenFile(config.ConfigFilePath, config.GetConfigName);
        }
        private void lbl_colorFilename_Click(object sender, EventArgs e)
        {
            OpenFile(config.ColorsFilePath, config.Filenames.Colors);
        }
        private void lbl_translate_Click(object sender, EventArgs e)
        {
            OpenFile(config.TranslateFilePath, config.Filenames.Translate);            
        }
        private void chkAppendEmpty_CheckedChanged(object sender, EventArgs e)
        {
            ConfigData.Instance.UpdateLogAppendEmpty(chkAppendEmpty.Checked);
        }
        private void chooseModelCall_ValueChanged(object sender, EventArgs e)
        {
            ConfigData.Instance.UpdateModelCallingRate((int)chooseModelCall.Value);
        }

        private void chBox_detailedLogging_CheckedChanged(object sender, EventArgs e)
        {
            ConfigData.Instance.UpdateDetailedLogging(chBox_detailedLogging.Checked);

        }
    }
}