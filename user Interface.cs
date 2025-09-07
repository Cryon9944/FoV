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
        private readonly object _pauseLock = new object();
        ConfigData configData;
        private readonly float zeroWeight = 0.0f;
        private bool _isInitializing = false;
        private PythonResult _lastPythonResult; // Для хранения последнего результатаt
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

            ConfigData.Instance.ConfigChanged += OnConfigChanged;
            InitializeComponent();

            // ЗАПУСКАЕМ ИНИЦИАЛИЗАЦИЮ В ОТДЕЛЬНОМ ПОТОКЕ
            Task.Run(async () => await InitializeAsync());
        }

        // ДОБАВЛЯЕМ АСИНХРОННУЮ ИНИЦИАЛИЗАЦИЮ
        private async Task InitializeAsync()
        {
            if (_isInitializing) return;
            _isInitializing = true;

            try
            {
                await Task.Delay(100); // Даем форме полностью инициализироваться

                this.Invoke((MethodInvoker)delegate
                {
                    InitializeCameraController();
                    InitializePythonProcessor();
                    _processingTimer.Start();
                });
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Async initialization error: {ex}");
            }
            finally
            {
                _isInitializing = false;
            }
        }
        private void InitializeCameraController()
        {
            try
            {
                _cameraController = new CameraController(0, VideoCapture.API.Any);

                // Подписываемся на события камеры - УБИРАЕМ OnFrameCaptured ЕСЛИ ОН ЕСТЬ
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
            }
            _captureCts?.Dispose();
            _captureTask?.Dispose();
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
            if (_isVideoPaused || frame == null || frame.IsEmpty) 
            {
                Debug.WriteLine("Frame captured but skipped (paused/empty)");
                return; }

            try
            {
                Debug.WriteLine($"Frame captured: {frame.Width}x{frame.Height}");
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
                    if (_frameQueue.Count < 2)
                    {
                        _frameQueue.Enqueue(frame.Clone());
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error processing camera frame: {ex}");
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
                    Debug.WriteLine($"Processing frame from queue. Queue size: {_frameQueue.Count}");
                }
            }

            if (frameToProcess == null || frameToProcess.IsEmpty)
                return;

            _isFrameProcessing = true;

            try
            {
                Debug.WriteLine("Sending frame to Python processor...");
                var result = await _pythonProcessor.ProcessFrameWithWeightAsync(
                    frameToProcess, zeroWeight, _processingCts.Token);

                Debug.WriteLine($"Python result received. Objects count: {result?.Objects?.Count}");
                Debug.WriteLine($"Python result error: {result?.Error}");

                if (result?.Objects?.Count > 0)
                {

                    lock (_detectionLock)
                    {
                        _currentDetections = result.Objects;
                    }
                    UpdateDetectionDisplay();
                }
                else
                {
                    lock (_detectionLock)
                    {
                        _currentDetections.Clear();
                    }
                    UpdateDetectionDisplay();
                }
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
                using (Bitmap tempBitmap = (Bitmap)_currentDisplayBitmap.Clone())
                {
                    lock (_detectionLock)
                    {
                        if (_currentDetections.Count > 0)
                        {
                            DrawDetectionResults(tempBitmap);
                        }
                    }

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
                    btn_refineDetection.Visible = false;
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
        private async void btn_refineDetection_Click(object sender, EventArgs e)
        {
            if (!_isVideoPaused || _currentDisplayBitmap == null)
            {
                ShowTemporaryMessage("Сначала приостановите видео и создайте чек");
                return;
            }

            int weight = (int)nud_weight.Value;
            if (weight <= 0)
            {
                ShowTemporaryMessage("Введите вес больше 0");
                return;
            }

            await RefinePredictionWithWeight(weight);
        }
        private async Task RefinePredictionWithWeight(float weight)
        {
            try
            {
                // Показываем индикатор загрузки
                ShowTemporaryMessage("Уточнение прогноза...");
                btn_refineDetection.Enabled = false;

                // Используем временный файл для конвертации - самый надежный способ
                string tempFile = Path.GetTempFileName() + ".jpg";

                try
                {
                    // Сохраняем Bitmap во временный файл
                    _currentDisplayBitmap.Save(tempFile, System.Drawing.Imaging.ImageFormat.Jpeg);

                    // Загружаем как Image<Bgr, byte> и затем в Mat
                    using (var tempImg = new Image<Bgr, byte>(tempFile))
                    using (var mat = tempImg.Mat.Clone())
                    {
                        var result = await _pythonProcessor.ProcessFrameWithWeightAsync(
                            mat, weight, _processingCts.Token);

                        //if (!string.IsNullOrEmpty(result.Error))
                        //{
                        //    ShowTemporaryMessage($"Ошибка: {result.Error}");
                        //    return;
                        //}

                        // Сохраняем результат для сравнения
                        _lastPythonResult = result;

                        // Обновляем детекции только если они изменились
                        bool detectionsChanged = !DetectionsAreEqual(_currentDetections, result.Objects);

                        if (detectionsChanged)
                        {
                            lock (_detectionLock)
                            {
                                _currentDetections = result.Objects;
                            }

                            // Перерисовываем изображение с новыми детекциями
                            UpdateDetectionDisplay();
                        }

                        // Показываем информацию о детекциях
                        ShowDetectionInfo();
                        LogDetectionResults();
                        //    // Показываем дополнительную информацию для режима с весом
                        //    if (result.Success.HasValue && result.PredictedWeight.HasValue)
                        //    {
                        //        string weightInfo = $"Режим с весом:\n";
                        //        weightInfo += $"Предсказано: {result.PredictedWeight:F2}g\n";
                        //        weightInfo += $"Введено: {weight:F2}g\n";

                        //        if (result.ErrorRate.HasValue)
                        //        {
                        //            weightInfo += $"Ошибка: {(result.ErrorRate.Value * 100):F1}%\n";
                        //        }

                        //        if (result.Confidence.HasValue)
                        //        {
                        //            weightInfo += $"Уверенность: {result.Confidence.Value:P0}";
                        //        }

                        //        if (result.Success.Value)
                        //        {
                        //            weightInfo += "\n✓ Прогноз успешно уточнен";
                        //        }
                        //        else
                        //        {
                        //            weightInfo += "\n⚠ Не удалось достичь требуемой точности";
                        //        }

                        //        if (detectionsChanged)
                        //        {
                        //            weightInfo += "\n🔁 Обнаружение изменено";
                        //        }
                        //        else
                        //        {
                        //            weightInfo += "\n➡ Обнаружение не изменилось";
                        //        }

                        //        ShowTemporaryMessage(weightInfo);
                        //    }

                        //    // Обновляем лог с новыми данными
                        //    LogDetectionResults();
                        //}
                    }
                }
                finally
                {
                    // Удаляем временный файл
                    if (File.Exists(tempFile))
                    {
                        try { File.Delete(tempFile); } catch { }
                    }
                }
            }
            catch (Exception ex)
            {
                ShowTemporaryMessage($"Ошибка уточнения: {ex.Message}");
            }
            finally
            {
                btn_refineDetection.Enabled = true;
            }
        }
        private bool DetectionsAreEqual(List<DetectedObject> oldDetections, List<DetectedObject> newDetections)
        {
            if (oldDetections == null && newDetections == null) return true;
            if (oldDetections == null || newDetections == null) return false;
            if (oldDetections.Count != newDetections.Count) return false;

            // Сравниваем по классам и количеству
            var oldGroups = oldDetections.GroupBy(d => d.Class).ToDictionary(g => g.Key, g => g.Count());
            var newGroups = newDetections.GroupBy(d => d.Class).ToDictionary(g => g.Key, g => g.Count());

            if (oldGroups.Count != newGroups.Count) return false;

            foreach (var kvp in oldGroups)
            {
                if (!newGroups.ContainsKey(kvp.Key) || newGroups[kvp.Key] != kvp.Value)
                {
                    return false;
                }
            }

            return true;
        }

        private void PauseVideo()
        {
            if (_isVideoPaused) return;
            btn_refineDetection.Visible = true;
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
                    if (_currentDetections.Count == 0 && !configData.LogSettings.AppendEmpty)
                        return;

                    Dictionary<string, int> detectionCounts = new Dictionary<string, int>();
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
                    Dictionary<string, int> classCounter = new Dictionary<string, int>();

                    foreach (var obj in _currentDetections)
                    {
                        string className = foodDictionary.ContainsKey(obj.Class) ?
                            foodDictionary[obj.Class] : obj.Class;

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

                    // ДОБАВЛЯЕМ ИНФОРМАЦИЮ О ВЕСЕ ЕСЛИ ЕСТЬ
                    if (_lastPythonResult != null)
                    {
                        result.AppendLine("\n= РЕЗУЛЬТАТ УТОЧНЕНИЯ =");
                        result.AppendLine($"Введенный вес: {nud_weight.Value:F2}g");

                        if (_lastPythonResult.PredictedWeight.HasValue)
                        {
                            result.AppendLine($"Предсказанный вес: {_lastPythonResult.PredictedWeight:F2}g");
                        }

                        if (_lastPythonResult.ErrorRate.HasValue)
                        {
                            result.AppendLine($"Ошибка: {_lastPythonResult.ErrorRate.Value * 100:F1}%");
                        }

                        if (_lastPythonResult.Confidence.HasValue)
                        {
                            result.AppendLine($"Уверенность: {_lastPythonResult.Confidence.Value:P0}");
                        }

                        if (_lastPythonResult.Success.HasValue)
                        {
                            result.AppendLine($"Статус: {(_lastPythonResult.Success.Value ? "✓ Успешно" : "⚠ Неудачно")}");
                        }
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
                StopContinuousCapture();
                _processingTimer?.Stop();
                _processingTimer?.Dispose();
                _processingTimer = null;
                _processingCts?.Cancel();

                if (_cameraController != null)
                {
                    _cameraController.FrameCaptured -= OnCameraFrameCaptured;
                    _cameraController.ErrorOccurred -= OnCameraError;
                    _cameraController.CameraStatusChanged -= OnCameraStatusChanged;
                }

                lock (_queueLock)
                {
                    foreach (var frame in _frameQueue)
                    {
                        frame?.Dispose();
                    }
                    _frameQueue.Clear();
                }

                _cameraController?.Dispose();
                _currentDisplayBitmap?.Dispose();
                _currentDisplayBitmap = null;

                lock (_detectionLock)
                {
                    _currentDetections.Clear();
                }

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