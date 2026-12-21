using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace CVI
{
    public partial class AdminPanelForm : Form
    {
        private readonly Timer updateTimer;
        private static ConfigData Config => ConfigData.Instance;

        public AdminPanelForm()
        {
            InitializeComponent();
            var config = Config;
            chkAppendEmpty.Checked = config.LogSettings.AppendEmpty;
            chBox_detailedLogging.Checked = config.DetailedLogging;
            chooseModelCall.Value = config.ModelCalling_ms;
            lbl_filenameweights.Text = config.Filenames.Weights;
            lbl_logname.Text = config.LogSettings.Filename;
            lbl_config.Text = config.GetConfigName;
            lbl_translate.Text = config.Filenames.Translate;
            lbl_colorFilename.Text = config.Filenames.Colors;

            if (Directory.Exists(config.ModelsDirectoryPath))
                comboBoxModels.Items.AddRange(Directory.GetFiles(config.ModelsDirectoryPath, config.ModelsExtension)
                    .Select(Path.GetFileName).ToArray());
            else
                ShowErrorMessage($"Папка '{config.ModelsDirectory}' не найдена: {config.ModelsDirectoryPath}");
            comboBoxModels.Text = config.ModelName;
            UpdateModelLabel();

            updateTimer = new Timer { Interval = 5000 };
            updateTimer.Tick += (sender, e) => UpdateModelLabel();
            updateTimer.Start();
        }

        private void UpdateModelLabel()
        {
            try
            {
                fullmodelPath.Text = Path.Combine(Config.ModelsDirectoryPath, Config.ModelName);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка при обновлении метки модели: {ex.Message}");
            }
        }

        private static void ShowErrorMessage(string message) =>
            MessageBox.Show(message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);

        private void comboBoxModels_SelectedIndexChanged(object sender, EventArgs e)
        {
            var model = comboBoxModels.SelectedItem?.ToString();
            if (model == null) return;
            try
            {
                Config.UpdateModelName(model);
                UpdateModelLabel();
            }
            catch (Exception ex)
            {
                ShowErrorMessage($"Ошибка сохранения модели: {ex.Message}");
            }
        }

        private static void OpenFile(string filePath, string fileName)
        {
            if (!File.Exists(filePath))
            {
                MessageBox.Show($"Файл {fileName} не найден!", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                Process.Start(new ProcessStartInfo(filePath) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                ShowErrorMessage($"Ошибка при открытии файла: {ex.Message}");
            }
        }

        private void labelweights_Click(object sender, EventArgs e) =>
            OpenFile(Config.WeightsFilePath, Config.Filenames.Weights);

        private void labellog_Click(object sender, EventArgs e) =>
            OpenFile(Config.LogFilePath, Config.LogSettings.Filename);

        private void lbl_config_Click(object sender, EventArgs e) =>
            OpenFile(Config.ConfigFilePath, Config.GetConfigName);

        private void lbl_colorFilename_Click(object sender, EventArgs e) =>
            OpenFile(Config.ColorsFilePath, Config.Filenames.Colors);

        private void lbl_translate_Click(object sender, EventArgs e) =>
            OpenFile(Config.TranslateFilePath, Config.Filenames.Translate);

        private void chkAppendEmpty_CheckedChanged(object sender, EventArgs e) =>
            Config.UpdateLogAppendEmpty(chkAppendEmpty.Checked);

        private void chooseModelCall_ValueChanged(object sender, EventArgs e) =>
            Config.UpdateModelCallingRate((int)chooseModelCall.Value);

        private void chBox_detailedLogging_CheckedChanged(object sender, EventArgs e) =>
            Config.UpdateDetailedLogging(chBox_detailedLogging.Checked);

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            updateTimer?.Dispose();
            base.OnFormClosed(e);
        }
    }
}
