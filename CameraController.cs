    using Emgu.CV;
    using System;
    using System.Diagnostics;
    using System.Threading;
    using System.Threading.Tasks;

    namespace CVI
    {   
        namespace CVI
        {
            public class CameraController : IDisposable
            {
                private VideoCapture _capture;
                private Mat _currentFrame = new Mat();
                private readonly object _syncLock = new object();
                private bool _isInitialized = false;
                private int _cameraIndex;
                private VideoCapture.API _captureApi;

                // События для уведомления UI
                public event Action<Mat> FrameCaptured;
                public event Action<string> ErrorOccurred;
                public event Action<bool> CameraStatusChanged;

                // Статистика работы камеры
                private int _successfulFrames = 0;
                private int _failedFrames = 0;
                private DateTime _lastErrorTime;

                public int CameraIndex => _cameraIndex;
                public bool IsOpened => _capture?.IsOpened ?? false;
                public double SuccessRate => (_successfulFrames + _failedFrames) == 0 ? 100 :
                    (_successfulFrames * 100.0) / (_successfulFrames + _failedFrames);
                public int FrameWidth => _capture?.Width ?? 0;
                public int FrameHeight => _capture?.Height ?? 0;

                public CameraController(int cameraIndex = 0, VideoCapture.API captureApi = VideoCapture.API.Any)
                {
                    _cameraIndex = cameraIndex;
                    _captureApi = captureApi;
                }

                public bool Initialize()
                {
                    try
                    {
                        if (_capture != null) _capture.Dispose();                   
                        _capture = new VideoCapture(_cameraIndex, _captureApi);

                        if (!_capture.IsOpened)
                        {
                            ErrorOccurred?.Invoke("Не удалось открыть камеру");
                            return false;
                        }

                        // Настройка параметров камеры
                        _capture.Set(Emgu.CV.CvEnum.CapProp.FrameWidth, 640);
                        _capture.Set(Emgu.CV.CvEnum.CapProp.FrameHeight, 480);
                        _capture.Set(Emgu.CV.CvEnum.CapProp.Fps, 30);

                        _isInitialized = true;
                        CameraStatusChanged?.Invoke(true);

                        ResetStats();
                        return true;
                    }
                    catch (Exception ex)
                    {
                        ErrorOccurred?.Invoke($"Ошибка инициализации камеры: {ex.Message}");
                        _isInitialized = false;
                        CameraStatusChanged?.Invoke(false);
                        return false;
                    }
                }

                public Mat GrabFrame()
                {
                    return GrabFrameWithRetry(3, 50);
                }

            public Mat GrabFrameWithRetry(int maxRetries = 3, int retryDelayMs = 50)
            {
                if (!_isInitialized || _capture == null)
                    throw new InvalidOperationException("Камера не инициализирована");

                int retryCount = 0;
                Mat frame = null;

                while (retryCount < maxRetries)
                {
                    try
                    {
                        bool success = false;
                        Mat capturedFrame = new Mat();

                        // Минимизируем время блокировки
                        lock (_syncLock)
                        {
                            success = _capture.Grab() &&
                                     _capture.Retrieve(capturedFrame) &&
                                     !capturedFrame.IsEmpty;
                        }

                        if (success)
                        {
                            _successfulFrames++;

                            // Для события создаем клон
                            FrameCaptured?.Invoke(capturedFrame.Clone());

                            // Возвращаем захваченный кадр
                            return capturedFrame;
                        }

                        capturedFrame.Dispose(); // Освобождаем неудачную попытку
                    }
                    catch (Exception ex) when (retryCount < maxRetries - 1)
                    {
                        Debug.WriteLine($"Ошибка захвата (попытка {retryCount + 1}): {ex.Message}");
                    }

                    retryCount++;

                    // Переинициализация после определенного количества неудач
                    if (retryCount == Math.Max(1, maxRetries / 2))
                    {
                        try { Reinitialize(); }
                        catch (Exception reinitEx)
                        {
                            Debug.WriteLine($"Ошибка переинициализации: {reinitEx.Message}");
                        }
                    }

                    if (retryCount < maxRetries)
                        Thread.Sleep(retryDelayMs);
                }

                // Все попытки исчерпаны
                _failedFrames++;
                _lastErrorTime = DateTime.Now;

                throw new Exception($"Не удалось захватить кадр после {maxRetries} попыток");
            }

            public async Task<Mat> GrabFrameAsync()
                {
                    return await GrabFrameWithRetryAsync(3, 50);
                }

                public async Task<Mat> GrabFrameWithRetryAsync(int maxRetries = 3, int retryDelayMs = 50)
                {
                    return await Task.Run(() => GrabFrameWithRetry(maxRetries, retryDelayMs));
                }

                public bool Reinitialize()
                {
                    try
                    {
                        if (_capture != null)
                        {
                            _capture.Stop();
                            Thread.Sleep(100);
                        }
                        return Initialize();
                    }
                    catch (Exception ex)
                    {
                        ErrorOccurred?.Invoke($"Ошибка переинициализации камеры: {ex.Message}");
                        return false;
                    }
                }

                public void ResetStats()
                {
                    _successfulFrames = 0;
                    _failedFrames = 0;
                    _lastErrorTime = DateTime.MinValue;
                }

                public CameraStatus GetStatus()
                {
                    return new CameraStatus
                    {
                        IsInitialized = _isInitialized,
                        IsOpened = IsOpened,
                        SuccessfulFrames = _successfulFrames,
                        FailedFrames = _failedFrames,
                        SuccessRate = SuccessRate,
                        LastErrorTime = _lastErrorTime,
                        FrameWidth = FrameWidth,
                        FrameHeight = FrameHeight
                    };
                }

                public void Dispose()
                {
                    try
                    {
                        if (_capture != null)
                        {
                            if (_capture.IsOpened)
                            {
                                _capture.Stop();
                            }
                            _capture.Dispose();
                            _capture = null;
                        }

                        _currentFrame?.Dispose();
                        _currentFrame = null;

                        _isInitialized = false;
                        CameraStatusChanged?.Invoke(false);
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"Ошибка освобождения ресурсов камеры: {ex}");
                    }
                }
            }

            public class CameraStatus
            {
                public bool IsInitialized { get; set; }
                public bool IsOpened { get; set; }
                public int SuccessfulFrames { get; set; }
                public int FailedFrames { get; set; }
                public double SuccessRate { get; set; }
                public DateTime LastErrorTime { get; set; }
                public int FrameWidth { get; set; }
                public int FrameHeight { get; set; }
            }
        }
    }
