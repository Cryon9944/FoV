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
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CVI
{
    public partial class MainForm : Form
    {
        private CameraController _cameraController;        
        private AdminPanelForm _adminForm;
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
        private DishColorDict colorDictionary;
        private CancellationTokenSource _captureCts;
        private Task _captureTask;
        private bool _isVideoPaused = false;
        private Bitmap _pausedFrame = null;
        private readonly object _pauseLock = new object();
        ConfigData configData;
        
        public MainForm()
        {
            configData = ConfigData.Instance;
            scriptPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, configData.PythonFilename);
            // Чтение JSON файлов
            string json_food_translate = File.ReadAllText(configData.TranslateFilename);
            foodDictionary = JsonConvert.DeserializeObject<Dictionary<string, string>>(json_food_translate);
            colorDictionary = new DishColorDict(configData.ColorFilename);
            //Таймер вызова Модели Питон
            _processingTimer = new System.Windows.Forms.Timer();
            _currentModelCallingInterval = configData.ModelCalling_ms;
            _processingTimer.Interval = _currentModelCallingInterval;
            _processingTimer.Tick += ProcessFrameQueue;
            _processingTimer.Start();
            ConfigData.Instance.ConfigChanged += OnConfigChanged;           
            InitializeComponent();
            InitializeCameraController();
            InitializePythonProcessor();
        }
        private void InitializeCameraController()
        {
            try
            {
                _cameraController = new CameraController(0, VideoCapture.API.Any);

                // Подписываемся на события камеры
                _cameraController.FrameCaptured += OnCameraFrameCaptured;
                _cameraController.ErrorOccurred += OnCameraError;
                _cameraController.CameraStatusChanged += OnCameraStatusChanged;

                if (!_cameraController.Initialize())
                {
                    MessageBox.Show("Не удалось инициализировать камеру", "Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    Close();
                    return;
                }

                // Запускаем непрерывный захват кадров
                StartContinuousCapture();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Camera error: {ex.Message}", "Error",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                Close();
            }
        }

        private void OnCameraError(string errorMessage)
        {
            Debug.WriteLine($"Camera error: {errorMessage}");
            // Можно показать сообщение пользователю
            this.Invoke((MethodInvoker)delegate
            {
                ShowTemporaryMessage($"Ошибка камеры: {errorMessage}");
            });
        }

        private void OnCameraStatusChanged(bool isActive)
        {
            // Обновляем UI в зависимости от статуса камеры
            //this.Invoke((MethodInvoker)delegate
            //{
            //    statusLabel.Text = isActive ? "Камера активна" : "Камера неактивна";
            //    statusLabel.ForeColor = isActive ? Color.Green : Color.Red;
            //});
        }
        private void OnFrameCaptured(Mat frame)
        {
            // Обработка захваченного кадра
            if (_isVideoPaused) return;

            try
            {
                using (Image<Bgr, byte> img = frame.ToImage<Bgr, byte>())
                {
                    Bitmap bitmap = img.ToBitmap();

                    // ОБНОВЛЯЕМ ТЕКУЩИЙ КАДР
                    _currentDisplayBitmap?.Dispose();
                    _currentDisplayBitmap = (Bitmap)bitmap.Clone();

                    // ОБНОВЛЯЕМ ОТОБРАЖЕНИЕ
                    UpdateDetectionDisplay();
                }

                // Добавляем в очередь для обработки
                lock (_queueLock)
                {
                    if (_frameQueue.Count < 2)
                    {
                        _frameQueue.Enqueue(frame.Clone());
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error processing captured frame: {ex}");
            }
        }
        private void StartContinuousCapture()
        {
            _captureCts = new CancellationTokenSource();
            _captureTask = Task.Run(async () =>
            {
                while (!_captureCts.Token.IsCancellationRequested)
                {
                    if (_isVideoPaused)
                    {
                        await Task.Delay(100, _captureCts.Token);
                        continue;
                    }

                    try
                    {
                        // Захватываем кадр (автоматически вызовет OnCameraFrameCaptured)
                        await _cameraController.GrabFrameAsync();

                        // Небольшая пауза для контроля FPS
                        await Task.Delay(33, _captureCts.Token); // ~30 FPS
                    }
                    catch (OperationCanceledException)
                    {
                        // Игнорируем отмену
                        break;
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"Continuous capture error: {ex}");
                        await Task.Delay(100, _captureCts.Token);
                    }
                }
            }, _captureCts.Token);
        }

        private void StopContinuousCapture()
        {
            _captureCts?.Cancel();
            try
            {
                _captureTask?.Wait(1000);
            }
            catch (AggregateException)
            {
                // Игнорируем таймауты
            }
            _captureCts?.Dispose();
            _captureTask?.Dispose();
        }


        private void ProcessFrameFromController(object sender, EventArgs e)
        {
            if (_isVideoPaused) return;

            try
            {
                // Просто запрашиваем следующий кадр - обработка будет в OnFrameCaptured
                _cameraController.GrabFrame();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error grabbing frame: {ex}");
            }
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

        private void OnCameraFrameCaptured(Mat frame)
        {
            if (_isVideoPaused || frame == null || frame.IsEmpty) return;

            try
            {
                // Конвертируем Mat в Bitmap для отображения
                using (Image<Bgr, byte> img = frame.ToImage<Bgr, byte>())
                {
                    Bitmap bitmap = img.ToBitmap();

                    // ОБНОВЛЯЕМ ТЕКУЩИЙ КАДР
                    _currentDisplayBitmap?.Dispose();
                    _currentDisplayBitmap = (Bitmap)bitmap.Clone();

                    // ОБНОВЛЯЕМ ОТОБРАЖЕНИЕ
                    UpdateDetectionDisplay();
                }

                // Добавляем в очередь для обработки Python
                lock (_queueLock)
                {
                    if (_frameQueue.Count < 2) // Ограничиваем размер очереди
                    {
                        _frameQueue.Enqueue(frame.Clone());
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error processing camera frame: {ex}");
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

                    // НЕМЕДЛЕННО ОБНОВЛЯЕМ РАЗМЕТКУ ПРИ ПОЛУЧЕНИИ НОВЫХ ДАННЫХ
                    UpdateDetectionDisplay();
                }
                else
                {
                    lock (_detectionLock)
                    {
                        _currentDetections.Clear();
                    }
                    // Тоже обновляем (очищаем разметку)
                    UpdateDetectionDisplay();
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
                UpdateDetectionDisplay();
            }
            finally
            {
                frameToProcess?.Dispose();
                _isFrameProcessing = false;
            }
        }
        private void UpdateDetectionDisplay()
        {
            if (IsDisposed || winvid.IsDisposed || _currentDisplayBitmap == null || _isVideoPaused)
                return;

            try
            {
                if (winvid.InvokeRequired)
                {
                    winvid.BeginInvoke((MethodInvoker)delegate
                    {
                        UpdatePictureBoxWithDetections();
                    });
                }
                else
                {
                    UpdatePictureBoxWithDetections();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"UpdateDetectionDisplay error: {ex}");
            }
        }

        private void UpdatePictureBoxWithDetections()
        {
            if (IsDisposed || winvid.IsDisposed || _currentDisplayBitmap == null || _isVideoPaused)
                return;

            try
            {
                // Создаем копию текущего кадра
                using (Bitmap tempBitmap = (Bitmap)_currentDisplayBitmap.Clone())
                {
                    // Рисуем разметку если есть детекции
                    lock (_detectionLock)
                    {
                        if (_currentDetections.Count > 0)
                        {
                            DrawDetectionResults(tempBitmap);
                        }
                    }

                    // Обновляем PictureBox
                    var oldImage = winvid.Image;
                    winvid.Image = (Bitmap)tempBitmap.Clone();
                    oldImage?.Dispose();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"UpdatePictureBoxWithDetections error: {ex}");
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
                    using (Font font = new Font("Arial", 12, FontStyle.Bold))
                    using (Brush textBrush = new SolidBrush(Color.Yellow))
                    using (Brush bgBrush = new SolidBrush(Color.FromArgb(128, 0, 0, 0)))
                    {
                        Color boxColor;
                        Color textColor;
                            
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
                            boxColor = colorDictionary[obj.Class];
                            textColor = GetContrastColor(boxColor);
                            using (Pen pen = new Pen(boxColor, 3))
                            {      // Рисуем bounding box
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
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Draw error: {ex}");
            }
        }
        private Color GetContrastColor(Color backgroundColor)
        {
            // Вычисляем яркость цвета по формуле восприятия
            double luminance = (0.299 * backgroundColor.R + 0.587 * backgroundColor.G + 0.114 * backgroundColor.B) / 255;

            // Возвращаем белый или черный в зависимости от яркости фона
            return luminance > 0.5 ? Color.Black : Color.White;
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
                        if (_currentDetections.Count == 0|| _currentDetections == null) {
                            ShowTemporaryMessage("Ничего не обнаружено");
                            if (configData.LogSettings.AppendEmpty) LogDetectionResults();
                            return;     
                        }
                    }
                    // Если есть объекты - приостанавливаем видео
                    PauseVideo();
                    LogDetectionResults();
                    btn_createCheck.Text = "Продолжить видео";
                }
            }
        }

        private void PauseVideo()
        {
            if (_isVideoPaused) return;

            _isVideoPaused = true;
            _processingTimer?.Stop();

            // Останавливаем непрерывный захват
            StopContinuousCapture();

            winvid.Invoke((MethodInvoker)delegate
            {
                if (_currentDisplayBitmap != null)
                {
                    // Создаем копию и рисуем разметку
                    using (Bitmap pausedBitmap = (Bitmap)_currentDisplayBitmap.Clone())
                    {
                        DrawDetectionResults(pausedBitmap);
                        winvid.Image?.Dispose();
                        winvid.Image = (Bitmap)pausedBitmap.Clone();
                    }
                }
            });

            ShowDetectionInfo();
        }

        private void ResumeVideo()
        {
            if (!_isVideoPaused) return;

            _isVideoPaused = false;

            // Возобновляем захват кадров
            StartContinuousCapture();

            // Возобновляем таймер обработки
            _processingTimer?.Start();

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
        private void LogDetectionResults()
        {
            try
            {
                lock (_detectionLock)
                {
                    // Создаем словарь для подсчета объектов по классам
                    Dictionary<string, int> detectionCounts = new Dictionary<string, int>();

                    foreach (var obj in _currentDetections)
                    {
                        if (obj?.Class == null) continue;

                        if (detectionCounts.ContainsKey(obj.Class))
                        {
                            detectionCounts[obj.Class]++;
                        }
                        else
                        {
                            detectionCounts[obj.Class] = 1;
                        }
                    }
                    // Создаем объект для логирования
                    var logEntry = new
                    {
                        model_name = configData.ModelName, 
                        predict = detectionCounts.Count != 0  ? detectionCounts : null
                    };

                    // Формируем запись с временной меткой
                    string timestamp = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss.ff");
                    var logRecord = new JObject
                    {
                        [timestamp] = JObject.FromObject(logEntry)
                    };


                    JObject existingLog = new JObject();
                    if (File.Exists(configData.LogSettings.Filename))
                    {
                        try
                        {
                            string existingContent = File.ReadAllText(configData.LogSettings.Filename);
                            if (!string.IsNullOrEmpty(existingContent))
                            {
                                existingLog = JObject.Parse(existingContent);
                            }
                        }
                        catch (Exception ex)
                        {
                            Debug.WriteLine($"Error reading log file: {ex.Message}");
                            existingLog = new JObject();
                        }
                    }
                     
                    // Добавляем новую запись
                    foreach (var property in logRecord.Properties())
                    {
                        existingLog[property.Name] = property.Value;
                    }

                    // Записываем обратно в файл
                    File.WriteAllText(configData.LogSettings.Filename, existingLog.ToString(Formatting.Indented));
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Logging error: {ex.Message}");
            }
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
                    result.AppendLine("= ОБНАРУЖЕННЫЕ ОБЪЕКТЫ =");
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
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            try
            {
                StopContinuousCapture();

                // 2. Остановка таймера обработки
                _processingTimer?.Stop();
                _processingTimer?.Dispose();
                _processingTimer = null;

                // 3. Отмена всех операций
                _processingCts?.Cancel();

                // 4. Отписываемся от событий камеры
                if (_cameraController != null)
                {
                    _cameraController.FrameCaptured -= OnCameraFrameCaptured;
                    _cameraController.ErrorOccurred -= OnCameraError;
                    _cameraController.CameraStatusChanged -= OnCameraStatusChanged;
                }

                // 5. Очистка очереди кадров
                lock (_queueLock)
                {
                    foreach (var frame in _frameQueue)
                    {
                        frame?.Dispose();
                    }
                    _frameQueue.Clear();
                }

                // 5. Остановка и освобождение камеры через контроллер
                _cameraController?.Dispose();

                // 6. Освобождение рисовки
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

                // 9. Отписка от событий
                if (_cameraController != null)
                {
                    _cameraController.FrameCaptured -= OnFrameCaptured;
                    _cameraController.ErrorOccurred -= OnCameraError;
                    _cameraController.CameraStatusChanged -= OnCameraStatusChanged;
                }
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