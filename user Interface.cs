using CVI.CVI;
using Emgu.CV;
using Emgu.CV.Structure;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CVI
{
    public partial class MainForm : Form
    {
        private readonly ConfigData configData;
        private readonly Dictionary<string, string> foodDictionary;
        private readonly Dictionary<string, Color> colorDictionary;
        private readonly System.Windows.Forms.Timer _processingTimer;
        private readonly CancellationTokenSource _processingCts = new CancellationTokenSource();
        private readonly object _frameLock = new object();
        private readonly object _detectionLock = new object();
        private readonly Queue<Mat> _frameQueue = new Queue<Mat>();
        private readonly List<DetectedObject> _currentDetections = new List<DetectedObject>();
        private Bitmap _currentDisplayBitmap;
        private Mat _lastCapturedMat;
        private PythonResult _lastPythonResult;
        private CameraController _cameraController;
        private AdminPanelForm _adminForm;
        private PythonProcessor _pythonProcessor;
        private CancellationTokenSource _captureCts;
        private Task _captureTask;
        private volatile bool _isVideoPaused;
        private bool _isFrameProcessing;

        public MainForm()
        {
            configData = ConfigData.Instance;
            foodDictionary = JsonConvert.DeserializeObject<Dictionary<string, string>>(
                File.ReadAllText(configData.TranslateFilePath));
            colorDictionary = JsonConvert.DeserializeObject<Dictionary<string, string>>(
                File.ReadAllText(configData.ColorsFilePath)).ToDictionary(
                    pair => pair.Key, pair => ColorTranslator.FromHtml(pair.Value), StringComparer.OrdinalIgnoreCase);
            InitializeComponent();

            _processingTimer = new System.Windows.Forms.Timer { Interval = configData.ModelCalling_ms };
            _processingTimer.Tick += ProcessFrameQueue;
            configData.ConfigChanged += OnConfigChanged;
            Shown += async (sender, e) =>
            {
                await Task.Delay(100);
                if (IsDisposed || !InitializeCameraController()) return;
                InitializePythonProcessor();
                if (!IsDisposed) _processingTimer.Start();
            };
        }

        private bool InitializeCameraController()
        {
            try
            {
                _cameraController = new CameraController();
                _cameraController.FrameCaptured += OnCameraFrameCaptured;
                _cameraController.ErrorOccurred += OnCameraError;
                if (!_cameraController.Initialize())
                {
                    MessageBox.Show("Не удалось инициализировать камеру", "Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    Close();
                    return false;
                }
                StartContinuousCapture();
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Camera error: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                Close();
                return false;
            }
        }

        private void InitializePythonProcessor()
        {
            try
            {
                _pythonProcessor = new PythonProcessor(
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, configData.Filenames.Python));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to initialize Python processor: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnCameraError(string errorMessage)
        {
            Debug.WriteLine($"Camera error: {errorMessage}");
            if (IsDisposed) return;
            Action show = () => ShowTemporaryMessage($"Ошибка камеры: {errorMessage}");
            if (InvokeRequired) BeginInvoke(show);
            else show();
        }

        private void StartContinuousCapture()
        {
            var cts = new CancellationTokenSource();
            _captureCts = cts;
            _captureTask = Task.Run(async () =>
            {
                while (!cts.IsCancellationRequested)
                {
                    try
                    {
                        await _cameraController.GrabFrameAsync(cts.Token);
                        await Task.Delay(33, cts.Token);
                    }
                    catch (OperationCanceledException) { break; }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"Continuous capture error: {ex}");
                        try { await Task.Delay(100, cts.Token); }
                        catch (OperationCanceledException) { break; }
                    }
                }
            }, cts.Token);
        }

        private void StopContinuousCapture()
        {
            var cts = _captureCts;
            var task = _captureTask;
            _captureCts = null;
            _captureTask = null;
            if (cts == null) return;
            cts.Cancel();
            try { task?.Wait(1000); }
            catch (AggregateException) { }
            cts.Dispose();
            task?.Dispose();
        }

        private void OnCameraFrameCaptured(Mat frame)
        {
            if (_isVideoPaused || frame == null || frame.IsEmpty) return;
            try
            {
                Bitmap display;
                using (var image = frame.ToImage<Bgr, byte>())
                    display = image.ToBitmap();
                lock (_frameLock)
                {
                    _lastCapturedMat?.Dispose();
                    _lastCapturedMat = frame.Clone();
                    _currentDisplayBitmap?.Dispose();
                    _currentDisplayBitmap = display;
                    if (_frameQueue.Count < 2) _frameQueue.Enqueue(frame.Clone());
                }
                UpdateDetectionDisplay();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error processing camera frame: {ex}");
            }
        }

        private async void ProcessFrameQueue(object sender, EventArgs e)
        {
            if (_isFrameProcessing || _pythonProcessor == null || IsDisposed) return;
            Mat frame;
            lock (_frameLock)
                frame = _frameQueue.Count > 0 ? _frameQueue.Dequeue() : null;
            if (frame == null || frame.IsEmpty)
            {
                frame?.Dispose();
                return;
            }

            _isFrameProcessing = true;
            try
            {
                var result = await _pythonProcessor.ProcessFrameWithWeightAsync(frame, 0f, _processingCts.Token);
                lock (_detectionLock)
                    _currentDetections.Clear();
                if (result?.Objects != null) _currentDetections.AddRange(result.Objects);
                UpdateDetectionDisplay();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Frame processing error: {ex}");
                lock (_detectionLock) _currentDetections.Clear();
                UpdateDetectionDisplay();
            }
            finally
            {
                frame.Dispose();
                _isFrameProcessing = false;
            }
        }

        private void UpdateDetectionDisplay()
        {
            if (IsDisposed || winvid.IsDisposed) return;
            if (winvid.InvokeRequired)
            {
                try { winvid.BeginInvoke((Action)UpdateDetectionDisplay); }
                catch (Exception ex) { Debug.WriteLine($"UpdateDetectionDisplay error: {ex.Message}"); }
                return;
            }
            RefreshVideo(true);
        }

        private void RefreshVideo(bool drawDetections)
        {
            if (IsDisposed || winvid.IsDisposed) return;
            Bitmap next = null;
            try
            {
                lock (_frameLock)
                {
                    if (_currentDisplayBitmap == null) return;
                    next = (Bitmap)_currentDisplayBitmap.Clone();
                }
                if (drawDetections) DrawDetectionResults(next);
                var old = winvid.Image;
                winvid.Image = next;
                next = null;
                old?.Dispose();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Video rendering error: {ex}");
            }
            finally
            {
                next?.Dispose();
            }
        }

        private void OnConfigChanged(object sender, EventArgs e)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                BeginInvoke((Action)(() => OnConfigChanged(sender, e)));
                return;
            }
            int interval = configData.ModelCalling_ms;
            if (_processingTimer.Interval == interval) return;
            bool running = _processingTimer.Enabled;
            _processingTimer.Stop();
            _processingTimer.Interval = interval;
            if (running) _processingTimer.Start();
            Debug.WriteLine($"Model calling interval changed to: {interval}ms");
        }

        private void DrawDetectionResults(Bitmap bitmap)
        {
            if (bitmap == null || IsDisposed) return;
            try
            {
                lock (_detectionLock)
                {
                    if (_currentDetections.Count == 0) return;
                    using (Graphics g = Graphics.FromImage(bitmap))
                    using (Font font = new Font("Arial", 12, FontStyle.Bold))
                    using (Brush textBrush = new SolidBrush(Color.GhostWhite))
                    using (Brush bgBrush = new SolidBrush(Color.FromArgb(128, 0, 0, 0)))
                    {
                        foreach (var obj in _currentDetections)
                        {
                            if (obj?.Bbox == null || obj.Bbox.Count < 4) continue;
                            var bbox = obj.Bbox;
                            int x = (int)bbox[0], y = (int)bbox[1];
                            int width = (int)(bbox[2] - bbox[0]);
                            int height = (int)(bbox[3] - bbox[1]);
                            if (x < 0 || y < 0 || width <= 0 || height <= 0 ||
                                x + width > bitmap.Width || y + height > bitmap.Height) continue;

                            var rect = new Rectangle(x, y, width, height);
                            using (var pen = new Pen(colorDictionary[obj.Class], 3))
                            {
                                g.DrawRectangle(pen, rect);
                                string label = $"{obj.Class} {obj.Confidence * 100:F1}%";
                                SizeF textSize = g.MeasureString(label, font);
                                float textX = Math.Max(0, Math.Min(rect.X, bitmap.Width - textSize.Width));
                                float textY = Math.Max(0, Math.Min(rect.Y - textSize.Height, bitmap.Height - textSize.Height));
                                g.FillRectangle(bgBrush, textX, textY, textSize.Width, textSize.Height);
                                g.DrawString(label, font, textBrush, textX, textY);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Draw error: {ex}");
            }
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

        private void btn_createCheck_Click(object sender, EventArgs e)
        {
            if (_isVideoPaused)
            {
                ResumeVideo();
                btn_createCheck.Text = "Создать чек";
            }
            else
            {
                PauseVideoAndProcessWithWeight();
            }
        }

        private async void PauseVideoAndProcessWithWeight()
        {
            btn_createCheck.Enabled = false;
            try
            {
                PauseVideo();
                btn_createCheck.Text = "Продолжить видео";
                float weight = (int)nud_weight.Value;
                Mat frame;
                lock (_frameLock) frame = _lastCapturedMat?.Clone();
                if (frame == null)
                {
                    ShowTemporaryMessage("Нет доступных кадров для обработки");
                    return;
                }
                using (frame)
                {
                    var result = await _pythonProcessor.ProcessFrameWithWeightAsync(frame, weight, _processingCts.Token);
                    lock (_detectionLock)
                    {
                        _currentDetections.Clear();
                        if (result.Objects != null) _currentDetections.AddRange(result.Objects);
                    }
                    _lastPythonResult = result;
                    UpdateDetectionDisplay();
                    ShowDetectionInfo();
                    LogDetectionResults();
                }
            }
            catch (Exception ex)
            {
                ShowTemporaryMessage($"Ошибка обработки: {ex.Message}");
            }
            finally
            {
                btn_createCheck.Enabled = true;
            }
        }

        private void PauseVideo()
        {
            if (_isVideoPaused) return;
            _isVideoPaused = true;
            _processingTimer?.Stop();
            StopContinuousCapture();
            UpdateDetectionDisplay();
            ShowDetectionInfo();
        }

        private void ResumeVideo()
        {
            if (!_isVideoPaused) return;
            _isVideoPaused = false;
            StartContinuousCapture();
            _processingTimer?.Start();
            RefreshVideo(false);
            _lastPythonResult = null;
        }

        private void LogDetectionResults()
        {
            try
            {
                lock (_detectionLock)
                {
                    if (_currentDetections.Count == 0 && !configData.LogSettings.AppendEmpty)
                        return;
                    var detectionCounts = new Dictionary<string, int>();
                    foreach (var obj in _currentDetections)
                    {
                        if (obj?.Class == null) continue;
                        detectionCounts[obj.Class] = detectionCounts.ContainsKey(obj.Class)
                            ? detectionCounts[obj.Class] + 1 : 1;
                    }

                    var logEntry = new
                    {
                        model_name = configData.ModelName,
                        predict = detectionCounts.Count > 0 ? detectionCounts : null,
                        weight_info = _lastPythonResult != null ? new
                        {
                            input_weight = (float)nud_weight.Value,
                            predicted_weight = _lastPythonResult.PredictedWeight,
                            error_rate = _lastPythonResult.ErrorRate,
                            confidence = _lastPythonResult.Confidence,
                            success = _lastPythonResult.Success
                        } : null,
                        timestamp = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss.fff")
                    };

                    JObject existingLog = new JObject();
                    if (File.Exists(configData.LogFilePath))
                    {
                        try
                        {
                            string existingContent = File.ReadAllText(configData.LogFilePath);
                            if (!string.IsNullOrEmpty(existingContent)) existingLog = JObject.Parse(existingContent);
                        }
                        catch (Exception ex)
                        {
                            Debug.WriteLine($"Error reading log file: {ex.Message}");
                            existingLog = new JObject();
                        }
                    }
                    existingLog[DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss.ff")] = JObject.FromObject(logEntry);
                    File.WriteAllText(configData.LogFilePath, existingLog.ToString(Formatting.Indented));
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Logging error: {ex.Message}");
            }
        }

        private async void ShowTemporaryMessage(string message)
        {
            tbox_check.Text = message;
            await Task.Delay(5000);
            if (!IsDisposed && !tbox_check.IsDisposed && tbox_check.Text == message)
                tbox_check.Text = string.Empty;
        }

        private void ShowDetectionInfo()
        {
            try
            {
                lock (_detectionLock)
                {
                    var classCounter = new Dictionary<string, int>();
                    foreach (var obj in _currentDetections)
                    {
                        string className = foodDictionary.ContainsKey(obj.Class)
                            ? foodDictionary[obj.Class] : obj.Class;
                        classCounter[className] = classCounter.ContainsKey(className)
                            ? classCounter[className] + 1 : 1;
                    }

                    var result = new StringBuilder();
                    result.AppendLine("ОБНАРУЖЕННЫЕ ОБЪЕКТЫ");
                    result.AppendLine($"Время: {DateTime.Now:HH:mm:ss}");
                    result.AppendLine("----------------------------");
                    foreach (var entry in classCounter)
                        result.AppendLine($"{entry.Key}: {entry.Value} шт.");
                    result.AppendLine("----------------------------");
                    result.AppendLine($"Всего: {_currentDetections.Count} объектов");

                    if (_lastPythonResult != null)
                    {
                        result.AppendLine("\nИНФОРМАЦИЯ О ВЕСЕ");
                        result.AppendLine($"Введенный вес: {nud_weight.Value:F2}g");
                        if (_lastPythonResult.PredictedWeight.HasValue)
                            result.AppendLine($"Предсказанный вес: {_lastPythonResult.PredictedWeight:F2}g");
                        if (_lastPythonResult.ErrorRate.HasValue)
                            result.AppendLine($"Ошибка: {_lastPythonResult.ErrorRate.Value * 100:F1}%");
                        if (_lastPythonResult.Success.HasValue)
                            result.AppendLine($"Статус: {(_lastPythonResult.Success.Value ? "Успешно" : "Неудачно")}");
                    }
                    tbox_check.Text = result.ToString();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Markup error: {ex}");
                tbox_check.Text = $"Ошибка: {ex.Message}";
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            try
            {
                configData.ConfigChanged -= OnConfigChanged;
                StopContinuousCapture();
                _processingTimer.Stop();
                _processingTimer.Dispose();
                _processingCts.Cancel();
                if (_cameraController != null)
                {
                    _cameraController.FrameCaptured -= OnCameraFrameCaptured;
                    _cameraController.ErrorOccurred -= OnCameraError;
                    _cameraController.Dispose();
                    _cameraController = null;
                }
                lock (_frameLock)
                {
                    _lastCapturedMat?.Dispose();
                    _lastCapturedMat = null;
                    foreach (var frame in _frameQueue) frame?.Dispose();
                    _frameQueue.Clear();
                    _currentDisplayBitmap?.Dispose();
                    _currentDisplayBitmap = null;
                }
                lock (_detectionLock) _currentDetections.Clear();
                if (winvid != null && !winvid.IsDisposed)
                {
                    winvid.Image?.Dispose();
                    winvid.Image = null;
                }
                _pythonProcessor?.Dispose();
                _pythonProcessor = null;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error during form closing: {ex}");
            }
            finally
            {
                base.OnFormClosing(e);
            }
        }

        private void tableLayoutPanel1_Paint(object sender, PaintEventArgs e)
        {
        }

        private void label1_Click(object sender, EventArgs e)
        {
        }

        private void tbox_check_TextChanged(object sender, EventArgs e)
        {
        }
    }
}
