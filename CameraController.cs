using Emgu.CV;
using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace CVI.CVI
{
    public class CameraController : IDisposable
    {
        private VideoCapture _capture;
        private readonly object _syncLock = new object();
        private bool _isInitialized;

        public event Action<Mat> FrameCaptured;
        public event Action<string> ErrorOccurred;

        public bool Initialize()
        {
            try
            {
                lock (_syncLock)
                {
                    _capture?.Dispose();
                    _capture = new VideoCapture(0, VideoCapture.API.Any);
                    if (!_capture.IsOpened)
                    {
                        ErrorOccurred?.Invoke("Не удалось открыть камеру");
                        return false;
                    }
                    _capture.Set(Emgu.CV.CvEnum.CapProp.FrameWidth, 640);
                    _capture.Set(Emgu.CV.CvEnum.CapProp.FrameHeight, 480);
                    _capture.Set(Emgu.CV.CvEnum.CapProp.Fps, 30);
                    _isInitialized = true;
                }
                return true;
            }
            catch (Exception ex)
            {
                ErrorOccurred?.Invoke($"Ошибка инициализации камеры: {ex.Message}");
                _isInitialized = false;
                return false;
            }
        }

        public Task GrabFrameAsync(CancellationToken cancellationToken = default) =>
            Task.Run(() => GrabFrame(cancellationToken), cancellationToken);

        private void GrabFrame(CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            if (!_isInitialized)
                throw new InvalidOperationException("Камера не инициализирована");

            for (int retry = 0; retry < 3; retry++)
            {
                try
                {
                    token.ThrowIfCancellationRequested();
                    using (var frame = new Mat())
                    {
                        bool captured;
                        lock (_syncLock)
                        {
                            captured = _capture != null && _capture.IsOpened &&
                                _capture.Grab() && _capture.Retrieve(frame) && !frame.IsEmpty;
                        }
                        if (captured)
                        {
                            var eventFrame = frame.Clone();
                            Task.Run(() =>
                            {
                                try { FrameCaptured?.Invoke(eventFrame); }
                                finally { eventFrame.Dispose(); }
                            });
                            return;
                        }
                    }
                }
                catch (Exception ex) when (retry < 2)
                {
                    Debug.WriteLine($"Ошибка захвата (попытка {retry + 1}): {ex.Message}");
                }

                if (retry == 0) Reinitialize();
                Thread.Sleep(50);
            }

            throw new Exception("Не удалось захватить кадр после 3 попыток");
        }

        private void Reinitialize()
        {
            try
            {
                lock (_syncLock) _capture?.Stop();
                Thread.Sleep(100);
                Initialize();
            }
            catch (Exception ex)
            {
                ErrorOccurred?.Invoke($"Ошибка переинициализации камеры: {ex.Message}");
            }
        }

        public void Dispose()
        {
            try
            {
                lock (_syncLock)
                {
                    if (_capture != null)
                    {
                        if (_capture.IsOpened) _capture.Stop();
                        _capture.Dispose();
                        _capture = null;
                    }
                }
                _isInitialized = false;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка освобождения ресурсов камеры: {ex}");
            }
        }
    }
}
