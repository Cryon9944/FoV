using Emgu.CV;
using Emgu.CV.Structure;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
namespace CVI
{
    public partial class MainForm : Form
    {
        private VideoCapture _capture;
        private Mat _currentFrame = new Mat();
        private readonly object _syncLock = new object();
        private AdminPanelForm _adminForm;
        private bool _isProcessing = false;
        string scriptPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Cotleta vision.py");

        public MainForm()
        {
            InitializeComponent();
            InitializeCamera();
        }

        private void InitializeCamera()
        {
            try
            {
                _capture = new VideoCapture(0, VideoCapture.API.Any);
                Application.Idle += ProcessFrame;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Camera error: {ex.Message}", "Error",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                Close();
            }
        }


        private void ProcessFrame(object sender, EventArgs e)
        {
            lock (_syncLock)
            {
                _capture.Read(_currentFrame);

                if (!_currentFrame.IsEmpty)
                {
                    using (Image<Bgr, byte> img = _currentFrame.ToImage<Bgr, byte>())
                    {
                        Bitmap bitmap = img.ToBitmap();
                        winvid.BeginInvoke(new Action(() => UpdatePictureBox(bitmap)));
                    }
                }
            }
        }

        private async void ProcessFrameWithPython()
        {
            if (_isProcessing) return;

            _isProcessing = true;
            markup.Enabled = false; // Блокируем кнопку на время обработки

            try
            {
                // Создаем копию текущего кадра для обработки
                Mat frameToProcess;
                lock (_syncLock)
                {
                    frameToProcess = _currentFrame.Clone();
                }

                // Запускаем обработку в отдельном потоке
                var result = await Task.Run(() => ProcessImageWithPython(frameToProcess));

                // Обновляем UI с результатами
                markupPicture.BeginInvoke(new Action(() =>
                {
                    if (result.ProcessedImage != null)
                    {
                        markupPicture.Image?.Dispose();
                        markupPicture.Image = result.ProcessedImage;
                    }


                    textboxFromPyt.Text = result.DetectedObjects.Replace(")", ")\r\n");
                }));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка обработки: {ex.Message}");
            }
            finally
            {
                _isProcessing = false;
                markup.BeginInvoke(new Action(() => markup.Enabled = true));
            }
        }

        private void UpdatePictureBox(Bitmap bitmap)
        {
            if (winvid.Image != null)
            {
                var oldImage = winvid.Image;
                winvid.Image = null;
                oldImage.Dispose();
            }
            winvid.Image = bitmap;
        }


        private (Bitmap ProcessedImage, string DetectedObjects) ProcessImageWithPython(Mat frame)
        {
            Process process = null;
            StringBuilder errorOutput = new StringBuilder();
            string rawOutput = string.Empty;

            try
            {
                // 1. Подготовка процесса Python
                var psi = new ProcessStartInfo
                {
                    FileName = "python.exe",
                    Arguments = $"\"{scriptPath}\"",
                    UseShellExecute = false,
                    RedirectStandardInput = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                };

                process = new Process { StartInfo = psi };

                // 2. Настройка обработчиков ошибок
                process.ErrorDataReceived += (sender, e) =>
                {
                    if (!string.IsNullOrEmpty(e.Data))
                    {
                        errorOutput.AppendLine(e.Data);
                        Debug.WriteLine($"Python STDERR: {e.Data}");
                    }
                };

                // 3. Запуск процесса
                process.Start();
                process.BeginErrorReadLine();

                // 4. Отправка изображения
                try
                {
                    byte[] imageBytes = frame.ToImage<Bgr, byte>().ToJpegData();
                    using (var stream = process.StandardInput.BaseStream)
                    {
                        stream.Write(imageBytes, 0, imageBytes.Length);
                        stream.Close(); // Явное закрытие важно для Python
                    }
                }
                catch (Exception ex)
                {
                    throw new Exception($"Ошибка отправки изображения в Python: {ex.Message}");
                }

                // 5. Чтение вывода с таймаутом
                var outputTask = Task.Run(() => process.StandardOutput.ReadToEnd());
                if (!outputTask.Wait(TimeSpan.FromSeconds(10)))
                {
                    throw new Exception("Таймаут чтения вывода Python");
                }

                rawOutput = outputTask.Result.Trim();
                Debug.WriteLine($"Python RAW Output: {rawOutput}");

                // 6. Ожидание завершения
                if (!process.WaitForExit(5000))
                {
                    throw new Exception("Таймаут ожидания завершения Python");
                }

                // 7. Проверка кода возврата
                if (process.ExitCode != 0)
                {
                    throw new Exception($"Python завершился с кодом {process.ExitCode}. Ошибки: {errorOutput}");
                }

                // 8. Проверка пустого вывода
                if (string.IsNullOrWhiteSpace(rawOutput))
                {
                    throw new Exception("Python не вернул данных");
                }

                // 9. Парсинг JSON
                PythonResult result;
                try
                {
                    result = JsonConvert.DeserializeObject<PythonResult>(rawOutput);
                }
                catch (JsonException ex)
                {
                    throw new Exception($"Ошибка парсинга JSON: {ex.Message}. Полученные данные: {rawOutput}");
                }

                // 10. Обработка ошибок из Python
                if (result?.Error != null)
                {
                    throw new Exception($"Python сообщил об ошибке: {result.Error}");
                }

                // 11. Декодирование изображения
                Bitmap processedImage = null;
                if (!string.IsNullOrEmpty(result?.Image))
                {
                    try
                    {
                        byte[] imageBytesResult = Convert.FromBase64String(result.Image);
                        using (var ms = new MemoryStream(imageBytesResult))
                        {
                            processedImage = new Bitmap(ms);
                        }
                    }
                    catch (Exception ex)
                    {
                        throw new Exception($"Ошибка декодирования Base64: {ex.Message}");
                    }
                }

                // 12. Форматирование результатов
                var objectsText = result?.Objects != null && result.Objects.Count > 0
                    ? string.Join("\n", result.Objects.Select(x => $"{x.Class} ({(x.Confidence * 100):F1}%)"))
                    : "Объекты не обнаружены";

                return (processedImage, objectsText);
            }
            catch (Exception ex)
            {
                // Логирование полной информации об ошибке
                Debug.WriteLine($"Полная ошибка обработки: {ex}\n" +
                               $"Python STDERR: {errorOutput}\n" +
                               $"Python STDOUT: {rawOutput}");

                return (null, $"Ошибка обработки: {ex.Message}\nДоп. информация: {errorOutput}");
            }
            finally
            {
                // Гарантированное завершение процесса
                try
                {
                    if (process != null && !process.HasExited)
                    {
                        process.Kill();
                        process.WaitForExit(1000);
                    }
                    process?.Dispose();
                }
                catch { }
            }
        }

        private class PythonResult
        {
            [JsonProperty("error")]
            public string Error { get; set; }

            [JsonProperty("objects")]
            public List<DetectedObject> Objects { get; set; }

            [JsonProperty("image")]
            public string Image { get; set; }
        }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {

            Application.Idle -= ProcessFrame;

            if (_capture != null)
            {
                if (_capture.IsOpened)
                    _capture.Stop();
                _capture.Dispose();
            }

            _currentFrame?.Dispose();
            winvid.Image?.Dispose();

            base.OnFormClosing(e);
        }

        private void adminButton_Click(object sender, EventArgs e)
        {
            // Если форма ещё не создана или была закрыта
            if (_adminForm == null || _adminForm.IsDisposed)
            {
                _adminForm = new AdminPanelForm();
                _adminForm.Show(this); // Привязываем к главному окну
            }
            else
            {
                // Если форма уже существует, просто активируем её
                _adminForm.BringToFront();
                _adminForm.Focus();
            }
        }

        private void markup_Click(object sender, EventArgs e)
        {
            if (_isProcessing || _currentFrame == null || _currentFrame.IsEmpty)
            {
                MessageBox.Show("Нет доступного изображения для обработки");
                return;
            }

            ProcessFrameWithPython();
        }

        public class DetectedObject
        {
            public string Class { get; set; }
            public float Confidence { get; set; }
            public List<float> Bbox { get; set; }
        }

        private void textboxFromPyt_TextChanged(object sender, EventArgs e)
        {

        }

        private void winvid_Click(object sender, EventArgs e)
        {

        }

        private void textFromPyt_Click(object sender, EventArgs e)
        {

        }

        private void label1_Click(object sender, EventArgs e)
        {

        }
    }
}