using Emgu.CV;
using Emgu.CV.Structure;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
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
        private PythonProcessor _pythonProcessor;
        string scriptPath;
        private readonly CancellationTokenSource _processingCts = new CancellationTokenSource();

        public MainForm()
        {
            var config = ConfigData.Instance;
            scriptPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, config.PythonFilename) ;
            InitializeComponent();
            InitializeCamera();
            InitializePythonProcessor();
        }

        private void InitializePythonProcessor()
        {
            try
            {
                _pythonProcessor = new PythonProcessor(scriptPath);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to initialize Python processor: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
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
            if (_isProcessing || _pythonProcessor == null) return;

            _isProcessing = true;
            markup.Enabled = false;

            try
            {
                Mat frameToProcess;
                lock (_syncLock)
                {
                    frameToProcess = _currentFrame.Clone();
                }

                var result = await _pythonProcessor.ProcessImageAsync(frameToProcess, _processingCts.Token);

                if (IsDisposed || markupPicture.IsDisposed || textboxFromPyt.IsDisposed)
                    return;

                this.Invoke((MethodInvoker)delegate
                {
                    if (markupPicture.Image != null)
                    {
                        var oldImage = markupPicture.Image;
                        markupPicture.Image = null;
                        oldImage.Dispose();
                    }

                    markupPicture.Image = result.ProcessedImage;
                    textboxFromPyt.Text = result.DetectedObjects.Replace(")", ")\r\n");
                });
            }
            catch (OperationCanceledException)
            {
                Debug.WriteLine("Processing was canceled");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Processing error: {ex}");
                MessageBox.Show(ex.Message, "Ошибка обработки",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                if (!IsDisposed)
                {
                    this.Invoke((MethodInvoker)delegate
                    {
                        markup.Enabled = true;
                        _isProcessing = false;
                    });
                }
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

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _processingCts.Cancel();
            Application.Idle -= ProcessFrame;

            if (_capture != null)
            {
                if (_capture.IsOpened)
                    _capture.Stop();
                _capture.Dispose();
            }

            _pythonProcessor?.Dispose();
            _currentFrame?.Dispose();
            winvid.Image?.Dispose();
            markupPicture.Image?.Dispose();

            base.OnFormClosing(e);
        }

        private void adminButton_Click(object sender, EventArgs e)
        {
            if (_adminForm == null || _adminForm.IsDisposed)
            {
                _adminForm = new AdminPanelForm();
                _adminForm.Show(this);
            }
            else
            {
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
    }

    

    public class PythonResult
    {
        [JsonProperty("error")]
        public string Error { get; set; }

        [JsonProperty("objects")]
        public List<DetectedObject> Objects { get; set; }

        [JsonProperty("image")]
        public string Image { get; set; }
    }

    public class DetectedObject
    {
        [JsonProperty("class")]
        public string Class { get; set; }

        [JsonProperty("confidence")]
        public float Confidence { get; set; }

        [JsonProperty("bbox")]
        public List<float> Bbox { get; set; }
    }
    public static class TaskExtensions
    {
        public static async Task<T> WithCancellation<T>(this Task<T> task, CancellationToken cancellationToken)
        {
            var tcs = new TaskCompletionSource<bool>();
            using (cancellationToken.Register(s => ((TaskCompletionSource<bool>)s).TrySetResult(true), tcs))
            {
                if (task != await Task.WhenAny(task, tcs.Task))
                    throw new OperationCanceledException(cancellationToken);
            }
            return await task;
        }
    }
}