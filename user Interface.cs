using Emgu.CV;
using Emgu.CV.Structure;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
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
        private System.Windows.Forms.Timer _processingTimer;
        private int _currentModelCallingInterval;
        private readonly object _timerLock = new object();
        private volatile bool _isFrameProcessing = false;
        private readonly Queue<Mat> _frameQueue = new Queue<Mat>();
        private readonly object _queueLock = new object();
        private Bitmap _currentDisplayBitmap;
        private List<DetectedObject> _currentDetections = new List<DetectedObject>();
        private readonly object _detectionLock = new object();
        private Dictionary<string, string> foodDictionary;
        private bool _isVideoPaused = false;
        private Bitmap _pausedFrame = null;
        private Bitmap _annotatedFrame = null; // Кадр с нарисованной разметкой
        private readonly object _pauseLock = new object();
        public MainForm()
        {
            var config = ConfigData.Instance;
            scriptPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, config.PythonFilename);
            // Чтение JSON файла
            string json = File.ReadAllText(config.TranslateFilename);
             foodDictionary = JsonConvert.DeserializeObject<Dictionary<string, string>>(json);
            //Таймер вызова Модели Питон
            _processingTimer = new System.Windows.Forms.Timer();
            _currentModelCallingInterval = config.ModelCalling_ms;
            _processingTimer.Interval = _currentModelCallingInterval;
            _processingTimer.Tick += ProcessFrameQueue;
            _processingTimer.Start();
            ConfigData.Instance.ConfigChanged += OnConfigChanged;
            var refreshTimer = new System.Windows.Forms.Timer { Interval = 15 }; 
            refreshTimer.Tick += (s, e) => RefreshDetectionDisplay();
            refreshTimer.Start();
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
            if (_isVideoPaused) return; // Не обрабатываем кадры на паузе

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

                    lock (_queueLock)
                    {
                        if (_frameQueue.Count < 2)
                        {
                            _frameQueue.Enqueue(_currentFrame.Clone());
                        }
                    }
                }
            }
        }
        private async void ProcessFrameQueue(object sender, EventArgs e)
        {
            if (_isFrameProcessing || _pythonProcessor == null || IsDisposed)
                return;

            Mat frameToProcess = null;
            lock (_queueLock)
            {
                if (_frameQueue.Count > 0)
                {
                    frameToProcess = _frameQueue.Dequeue();
                }
            }

            if (frameToProcess == null || frameToProcess.IsEmpty)
                return;

            _isFrameProcessing = true;

            try
            {
                var result = await _pythonProcessor.ProcessFrameContinuouslyAsync(
                    frameToProcess, _processingCts.Token);

                if (result?.Objects?.Count > 0)
                {
                    lock (_detectionLock)
                    {
                        _currentDetections = result.Objects;
                    }
                }
                else
                {
                    lock (_detectionLock)
                    {
                        _currentDetections.Clear();
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Игнорируем отмену
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Frame processing error: {ex}");
                lock (_detectionLock)
                {
                    _currentDetections.Clear();
                }
            }
            finally
            {
                frameToProcess?.Dispose();
                _isFrameProcessing = false;
            }
        }
        private void OnConfigChanged(object sender, EventArgs e)
        {
            if (IsDisposed) return;

            lock (_timerLock)
            {
                int newInterval = ConfigData.Instance.ModelCalling_ms;

                if (newInterval != _currentModelCallingInterval)
                {
                    _currentModelCallingInterval = newInterval;

                    this.Invoke((MethodInvoker)delegate
                    {
                        if (!IsDisposed && _processingTimer != null)
                        {
                            _processingTimer.Stop();
                            _processingTimer.Interval = newInterval;
                            _processingTimer.Start();

                            Debug.WriteLine($"Model calling interval changed to: {newInterval}ms");
                        }
                    });
                }
            }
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
                    using (Pen pen = new Pen(Color.Red, 3))
                    using (Font font = new Font("Arial", 12, FontStyle.Bold))
                    using (Brush textBrush = new SolidBrush(Color.Yellow))
                    using (Brush bgBrush = new SolidBrush(Color.FromArgb(128, 0, 0, 0)))
                    {
                        foreach (var obj in _currentDetections)
                        {
                            if (obj?.Bbox == null || obj.Bbox.Count < 4) continue;

                            var bbox = obj.Bbox;
                            int x = (int)bbox[0];
                            int y = (int)bbox[1];
                            int width = (int)(bbox[2] - bbox[0]);
                            int height = (int)(bbox[3] - bbox[1]);

                            // Проверяем валидность координат
                            if (x < 0 || y < 0 || width <= 0 || height <= 0 ||
                                x + width > bitmap.Width || y + height > bitmap.Height)
                            {
                                continue;
                            }

                            Rectangle rect = new Rectangle(x, y, width, height);

                            // Рисуем bounding box
                            g.DrawRectangle(pen, rect);

                            // Рисуем фон для текста
                            string label = $"{obj.Class} {obj.Confidence * 100:F1}%";
                            SizeF textSize = g.MeasureString(label, font);

                            // Проверяем, чтобы текст не выходил за границы
                            float textX = Math.Max(0, Math.Min(rect.X, bitmap.Width - textSize.Width));
                            float textY = Math.Max(0, Math.Min(rect.Y - textSize.Height, bitmap.Height - textSize.Height));

                            RectangleF textBg = new RectangleF(textX, textY, textSize.Width, textSize.Height);
                            g.FillRectangle(bgBrush, textBg);

                            // Рисуем текст
                            g.DrawString(label, font, textBrush, textX, textY);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Draw error: {ex}");
            }
        }


        private void UpdatePictureBox(Bitmap bitmap)
        {
            if (IsDisposed || winvid.IsDisposed || bitmap == null || _isVideoPaused)
                return;

            Bitmap oldDisplay = null;
            Bitmap oldImage = null;

            try
            {
                oldDisplay = _currentDisplayBitmap;
                _currentDisplayBitmap = (Bitmap)bitmap.Clone();

                if (winvid.InvokeRequired)
                {
                    winvid.Invoke((MethodInvoker)delegate
                    {
                        if (!IsDisposed && !winvid.IsDisposed && !_isVideoPaused)
                        {
                            oldImage = winvid.Image as Bitmap;
                            winvid.Image = (Bitmap)_currentDisplayBitmap.Clone();
                        }
                    });
                }
                else
                {
                    if (!IsDisposed && !winvid.IsDisposed && !_isVideoPaused)
                    {
                        oldImage = winvid.Image as Bitmap;
                        winvid.Image = (Bitmap)_currentDisplayBitmap.Clone();
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"UpdatePictureBox error: {ex}");
            }
            finally
            {
                oldDisplay?.Dispose();
                oldImage?.Dispose();
            }
        }
        private void RefreshDetectionDisplay()
        {
            if (IsDisposed || winvid.IsDisposed || _currentDisplayBitmap == null)
                return;

            Bitmap tempBitmap = null;
            Bitmap oldImage = null;

            try
            {
                lock (_detectionLock)
                {
                    if (_currentDetections.Count == 0)
                    {
                        // Если нет разметки - просто показываем чистый кадр
                        _annotatedFrame?.Dispose();
                        _annotatedFrame = null;

                        if (this.InvokeRequired)
                        {
                            this.Invoke((MethodInvoker)delegate
                            {
                                if (!IsDisposed && !winvid.IsDisposed && !_isVideoPaused)
                                {
                                    oldImage = winvid.Image as Bitmap;
                                    winvid.Image = (Bitmap)_currentDisplayBitmap.Clone();
                                    oldImage?.Dispose();
                                }
                            });
                        }
                        return;
                    }

                    // Создаем копию и рисуем разметку
                    tempBitmap = (Bitmap)_currentDisplayBitmap.Clone();
                    DrawDetectionResults(tempBitmap);

                    // Сохраняем кадр с разметкой
                    _annotatedFrame?.Dispose();
                    _annotatedFrame = (Bitmap)tempBitmap.Clone();
                }

                // Обновляем отображение
                if (this.InvokeRequired)
                {
                    this.Invoke((MethodInvoker)delegate
                    {
                        if (!IsDisposed && !winvid.IsDisposed && !_isVideoPaused)
                        {
                            oldImage = winvid.Image as Bitmap;
                            winvid.Image = (Bitmap)tempBitmap.Clone();
                            tempBitmap = null;
                            oldImage?.Dispose();
                        }
                    });
                }
                else
                {
                    if (!IsDisposed && !winvid.IsDisposed && !_isVideoPaused)
                    {
                        oldImage = winvid.Image as Bitmap;
                        winvid.Image = (Bitmap)tempBitmap.Clone();
                        tempBitmap = null;
                        oldImage?.Dispose();
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Refresh error: {ex}");
            }
            finally
            {
                tempBitmap?.Dispose();
                oldImage?.Dispose();
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            try
            {
                // 1. Остановка таймера в первую очередь
                _processingTimer?.Stop();
                _processingTimer?.Dispose();
                _processingTimer = null;
                // 2. Отмена всех операций
                _processingCts?.Cancel();
                // 3. Остановка обработки кадров
                Application.Idle -= ProcessFrame;
                // 4. Очистка очереди кадров
                lock (_queueLock)
                {
                    foreach (var frame in _frameQueue)
                    {
                        frame?.Dispose();
                    }
                    _frameQueue.Clear();
                }
                _pausedFrame?.Dispose();
                _pausedFrame = null;
                // 5. Остановка и освобождение камеры
                if (_capture != null)
                {
                    try
                    {
                        if (_capture.IsOpened)
                            _capture.Stop();
                        _capture.Dispose();
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"Error disposing capture: {ex}");
                    }
                }
                _annotatedFrame?.Dispose();
                _annotatedFrame = null;
                // 6. Освобождение текущего кадра
                _currentFrame?.Dispose();
                _currentFrame = null;
                //Освобождение рисовки
                _currentDisplayBitmap?.Dispose();
                _currentDisplayBitmap = null;
                lock (_timerLock)
                {
                    _processingTimer?.Stop();
                    _processingTimer?.Dispose();
                    _processingTimer = null;
                }
                lock (_detectionLock)
                {
                    _currentDetections.Clear();
                }
                // 7. Очистка PictureBox
                if (winvid != null && !winvid.IsDisposed)
                {
                    if (winvid.InvokeRequired)
                    {
                        winvid.Invoke((Action)(() =>
                        {
                            winvid.Image?.Dispose();
                            winvid.Image = null;
                        }));
                    }
                    else
                    {
                        winvid.Image?.Dispose();
                        winvid.Image = null;
                    }
                }
                // 8. Освобождение Python процессора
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
            lock (_pauseLock)
            {
                if (_isVideoPaused)
                {
                    // Возобновляем видео
                    ResumeVideo();
                    btn_createCheck.Text = "Создать чек";
                }
                else
                {
                    // Проверяем, есть ли обнаруженные объекты
                    lock (_detectionLock)
                    {
                        if (_currentDetections.Count == 0) { ShowTemporaryMessage("Ничего не обнаружено"); ; return;}
                    }
                    // Если есть объекты - приостанавливаем видео
                    PauseVideo();
                    btn_createCheck.Text = "Продолжить видео";
                }
            }
        }

        private void PauseVideo()
        {
            if (_isVideoPaused) return;

            _isVideoPaused = true;

            // Останавливаем таймеры обработки
            _processingTimer?.Stop();

            // Показываем сохраненный кадр с разметкой
            winvid.Invoke((MethodInvoker)delegate
            {
                Bitmap frameToShow = null;

                // Пробуем использовать аннотированный кадр
                if (_annotatedFrame != null)
                {
                    try
                    {
                        frameToShow = (Bitmap)_annotatedFrame.Clone();
                    }
                    catch
                    {
                        frameToShow = null;
                    }
                }

                // Если аннотированный не доступен, используем обычный
                if (frameToShow == null && _currentDisplayBitmap != null)
                {
                    try
                    {
                        frameToShow = (Bitmap)_currentDisplayBitmap.Clone();
                    }
                    catch
                    {
                        frameToShow = null;
                    }
                }

                // Если все else failed, создаем пустой bitmap
                if (frameToShow == null)
                {
                    frameToShow = new Bitmap(winvid.Width, winvid.Height);
                }

                winvid.Image?.Dispose();
                winvid.Image = frameToShow;
            });

            // Показываем информацию о детекциях
            ShowDetectionInfo();
        }

        private void ResumeVideo()
        {
            if (!_isVideoPaused) return;

            _isVideoPaused = false;

            // Возобновляем таймеры
            _processingTimer?.Start();

            // Очищаем сохраненный кадр (не обязательно, но для экономии памяти)
            _annotatedFrame?.Dispose();
            _annotatedFrame = null;

            // Возвращаем live видео
            winvid.Invoke((MethodInvoker)delegate
            {
                if (_currentDisplayBitmap != null)
                {
                    winvid.Image?.Dispose();
                    winvid.Image = (Bitmap)_currentDisplayBitmap.Clone();
                }
            });
        }
        private void ShowTemporaryMessage(string message)
        {
            tbox_check.Text = message;

            // Очищаем сообщение через 5 секунд
            Task.Delay(5000).ContinueWith(t =>
            {
                if (!IsDisposed && !tbox_check.IsDisposed)
                {
                    this.Invoke((MethodInvoker)delegate
                    {
                        if (tbox_check.Text == message) // Проверяем, что сообщение не изменилось
                        {
                            tbox_check.Text = string.Empty;
                        }
                    });
                }
            });
        }
        private void ShowDetectionInfo()
        {
            try
            {
                lock (_detectionLock)
                {
                    // Убрали проверку на Count == 0, так как вызываем только когда есть объекты
                    Dictionary<string, int> classCounter = new Dictionary<string, int>();

                    foreach (var obj in _currentDetections)
                    {
                        string className = foodDictionary.ContainsKey(obj.Class) ?
                            foodDictionary[obj.Class] : $"неизвестный класс {obj.Class}";

                        if (classCounter.ContainsKey(className))
                        {
                            classCounter[className]++;
                        }
                        else
                        {
                            classCounter[className] = 1;
                        }
                    }

                    StringBuilder result = new StringBuilder();
                    result.AppendLine("=== ОБНАРУЖЕННЫЕ ОБЪЕКТЫ ===");
                    result.AppendLine($"Время: {DateTime.Now:HH:mm:ss}");
                    result.AppendLine("----------------------------");

                    foreach (var entry in classCounter)
                    {
                        result.AppendLine($"{entry.Key}: {entry.Value} шт.");
                    }

                    result.AppendLine("----------------------------");
                    result.AppendLine($"Всего: {_currentDetections.Count} объектов");

                    tbox_check.Text = result.ToString();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Markup error: {ex}");
                tbox_check.Text = $"Ошибка: {ex.Message}";
            }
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