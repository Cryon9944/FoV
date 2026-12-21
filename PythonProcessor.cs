using CVI;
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
using System.Threading;
using System.Threading.Tasks;

public sealed class PythonProcessor : IDisposable
{
    private Process _process;
    private readonly string _scriptPath;
    private readonly SemaphoreSlim _semaphore = new SemaphoreSlim(1, 1);
    private bool _isDisposed;
    private readonly StreamWriter _logWriter;
    private int _timeoutSeconds = 45;
    private StreamWriter _stdinWriter;
    private StreamReader _stdoutReader;
    private readonly ManualResetEventSlim _readyEvent = new ManualResetEventSlim(false);
    private readonly StringBuilder _stderrBuilder = new StringBuilder();

    public PythonProcessor(string scriptPath)
    {
        _scriptPath = Path.GetFullPath(scriptPath);
        Directory.SetCurrentDirectory(Path.GetDirectoryName(_scriptPath));
        _logWriter = new StreamWriter("python_log.txt", true) { AutoFlush = true };
        StartPythonProcess();
    }

    private void StartPythonProcess()
    {
        lock (_semaphore)
        {
            try
            {
                if (_process != null && !_process.HasExited)
                {
                    _process.Kill();
                    _process.WaitForExit(1000);
                }

                _readyEvent.Reset();
                _stderrBuilder.Clear();

                string pythonExecutable = FindPythonExecutable();
                _logWriter.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] Starting Python process ({pythonExecutable})...");

                _process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = pythonExecutable,
                        Arguments = $"\"{_scriptPath}\"",
                        UseShellExecute = false,
                        RedirectStandardInput = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true,
                        StandardOutputEncoding = Encoding.UTF8,
                        StandardErrorEncoding = Encoding.UTF8,
                        WorkingDirectory = Path.GetDirectoryName(_scriptPath)
                    },
                    EnableRaisingEvents = true
                };

                _process.Exited += (sender, e) =>
                {
                    if (!_isDisposed)
                    {
                        _logWriter.WriteLine($"[WARNING] {DateTime.Now:HH:mm:ss.fff} - Process exited");
                    }
                };

                _process.ErrorDataReceived += (sender, e) =>
                {
                    if (!string.IsNullOrEmpty(e.Data))
                    {
                        lock (_stderrBuilder)
                            _stderrBuilder.AppendLine(e.Data);
                        _logWriter.WriteLine($"[FROM PYTHON] {e.Data}");
                    }
                };

                _process.Start();

                // Инициализируем потоки ПОСЛЕ запуска процесса
                _stdinWriter = _process.StandardInput;
                _stdoutReader = _process.StandardOutput;

                // Начинаем асинхронное чтение stderr
                _process.BeginErrorReadLine();

                // Запускаем ожидание READY в отдельном потоке
                Task.Run(() => WaitForReadySignal());

                // Ждем готовности с таймаутом
                if (!_readyEvent.Wait(TimeSpan.FromSeconds(10)))
                {
                    throw new TimeoutException(WithStderrTail("Python process initialization timeout"));
                }

                if (_process.HasExited)
                {
                    _process.WaitForExit();
                    throw new InvalidOperationException(WithStderrTail(
                        $"Python process exited before READY (exit code {_process.ExitCode})."));
                }

                _logWriter.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] Python process ready");
            }
            catch (Exception ex)
            {
                _logWriter.WriteLine($"[CRITICAL] {DateTime.Now:HH:mm:ss.fff} - Start failed: {ex}");
                throw;
            }
        }
    }

    private string FindPythonExecutable()
    {
        for (string dir = Path.GetDirectoryName(_scriptPath); dir != null; dir = Path.GetDirectoryName(dir))
        {
            string python = Path.Combine(dir, ".venv", "Scripts", "python.exe");
            if (File.Exists(python))
                return python;
        }

        return "python";
    }

    private string WithStderrTail(string message)
    {
        lock (_stderrBuilder)
        {
            return _stderrBuilder.Length == 0
                ? message
                : $"{message}{Environment.NewLine}stderr:{Environment.NewLine}{_stderrBuilder}";
        }
    }

    private void WaitForReadySignal()
    {
        try
        {
            string line;
            while ((line = _stdoutReader.ReadLine()) != null)
            {
                _logWriter.WriteLine($"[PYTHON STDOUT] {line}");
                if (line.Trim() == "READY")
                {
                    _readyEvent.Set();
                    return;
                }
            }

            _process.WaitForExit();
            _readyEvent.Set();
        }
        catch (Exception ex)
        {
            _logWriter.WriteLine($"[ERROR] Error reading stdout: {ex}");
            _readyEvent.Set(); // Все равно разрешаем продолжение
        }
    }

    public async Task<PythonResult> ProcessFrameWithWeightAsync(Mat frame, float weight, CancellationToken ct)
    {
        await _semaphore.WaitAsync(ct);
        try
        {
            using (var cts = CancellationTokenSource.CreateLinkedTokenSource(ct))
            {
                cts.CancelAfter(TimeSpan.FromSeconds(_timeoutSeconds));

                // Проверяем что потоки инициализированы
                if (_stdinWriter == null || _stdoutReader == null)
                {
                    throw new InvalidOperationException("Python process streams not initialized");
                }

                // Конвертируем изображение в JPEG
                byte[] imageData;
                using (var img = frame.ToImage<Bgr, byte>())
                {
                    imageData = img.ToJpegData(85);
                }

                // Подготавливаем бинарные данные
                byte[] weightBytes = BitConverter.GetBytes(weight);
                byte[] sizeBytes = BitConverter.GetBytes(imageData.Length);

                // Отправляем бинарные данные
                await _stdinWriter.BaseStream.WriteAsync(weightBytes, 0, 4, cts.Token);
                await _stdinWriter.BaseStream.WriteAsync(sizeBytes, 0, 4, cts.Token);
                await _stdinWriter.BaseStream.WriteAsync(imageData, 0, imageData.Length, cts.Token);
                await _stdinWriter.BaseStream.FlushAsync(cts.Token);

                _logWriter.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] Sent {imageData.Length} bytes with weight {weight}");

                // Читаем ответ
                string jsonResult = await _stdoutReader.ReadLineAsync();

                if (string.IsNullOrEmpty(jsonResult))
                    throw new Exception("Empty response from Python");

                _logWriter.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] Received response: {jsonResult}");

                return JsonConvert.DeserializeObject<PythonResult>(jsonResult);
            }
        }
        catch (Exception ex) when (!(ex is OperationCanceledException))
        {
            _logWriter.WriteLine($"[ERROR] {DateTime.Now:HH:mm:ss.fff} - {ex.GetType().Name}: {ex.Message}");
            RestartPythonProcess();
            throw;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task<PythonResult> ProcessFrameWithWeightAsync(ProcessingRequest request, CancellationToken ct)
    {
        return await ProcessFrameWithWeightAsync(request.Image, request.Weight, ct);
    }

    public async Task<(Bitmap ProcessedImage, string DetectedObjects, PythonResult Result)> ProcessImageAsync(
        Mat frame, float weight, CancellationToken ct)
    {
        await _semaphore.WaitAsync(ct);
        try
        {
            using (var cts = CancellationTokenSource.CreateLinkedTokenSource(ct))
            {
                cts.CancelAfter(TimeSpan.FromSeconds(_timeoutSeconds));

                var result = await ProcessFrameWithWeightAsync(frame, weight, cts.Token);

                if (!string.IsNullOrEmpty(result.Error))
                    throw new Exception(result.Error);

                // Создаем bitmap из исходного кадра
                Bitmap processedImage = null;
                if (frame != null && !frame.IsEmpty)
                {
                    using (var img = frame.ToImage<Bgr, byte>())
                    {
                        processedImage = img.ToBitmap();

                        // Рисуем детекции если они есть
                        if (result.Objects?.Count > 0)
                        {
                            DrawDetectionsOnBitmap(processedImage, result.Objects);
                        }
                    }
                }

                string objectsText = result.Objects?.Count > 0
                    ? string.Join("\n", result.Objects.Select(x => $"{x.Class} ({(x.Confidence * 100):F1}%)"))
                    : "No objects detected";

                return (processedImage, objectsText, result);
            }
        }
        finally
        {
            _semaphore.Release();
        }
    }

    private void DrawDetectionsOnBitmap(Bitmap bitmap, List<DetectedObject> detections)
    {
        using (Graphics g = Graphics.FromImage(bitmap))
        using (Pen pen = new Pen(Color.Red, 3))
        using (Brush textBrush = new SolidBrush(Color.Yellow))
        using (Brush bgBrush = new SolidBrush(Color.FromArgb(128, 0, 0, 0)))
        using (Font font = new Font("Arial", 12, FontStyle.Bold))
        {
            foreach (var obj in detections)
            {
                if (obj?.Bbox == null || obj.Bbox.Count < 4) continue;

                var bbox = obj.Bbox;
                int x = (int)bbox[0];
                int y = (int)bbox[1];
                int width = (int)(bbox[2] - bbox[0]);
                int height = (int)(bbox[3] - bbox[1]);

                // Рисуем bounding box
                g.DrawRectangle(pen, x, y, width, height);

                // Рисуем фон для текста
                string label = $"{obj.Class} {obj.Confidence * 100:F1}%";
                SizeF textSize = g.MeasureString(label, font);
                g.FillRectangle(bgBrush, x, y - textSize.Height, textSize.Width, textSize.Height);

                // Рисуем текст
                g.DrawString(label, font, textBrush, x, y - textSize.Height);
            }
        }
    }

    private void RestartPythonProcess()
    {
        lock (_semaphore)
        {
            try
            {
                _logWriter.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] Restarting process...");
                DisposeProcess();
                StartPythonProcess();
            }
            catch (Exception ex)
            {
                _logWriter.WriteLine($"[CRITICAL] {DateTime.Now:HH:mm:ss.fff} - Restart failed: {ex}");
                throw;
            }
        }
    }

    private void DisposeProcess()
    {
        try
        {
            if (_process != null)
            {
                if (!_process.HasExited)
                {
                    try { _process.Kill(); } catch { }
                    _process.WaitForExit(1000);
                }
                _process.Dispose();
            }

            _stdinWriter?.Dispose();
            _stdoutReader?.Dispose();
            _readyEvent?.Dispose();
        }
        catch (Exception ex)
        {
            _logWriter.WriteLine($"[WARNING] {DateTime.Now:HH:mm:ss.fff} - Dispose error: {ex}");
        }
        finally
        {
            _process = null;
            _stdinWriter = null;
            _stdoutReader = null;
        }
    }

    public void Dispose()
    {
        if (_isDisposed) return;
        _isDisposed = true;

        try
        {
            _logWriter.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] Disposing");
            _semaphore?.Dispose();
            DisposeProcess();
            _logWriter?.Dispose();
            _readyEvent?.Dispose();
        }
        catch { }
    }
}

public class ProcessingRequest
{
    public Mat Image { get; set; }
    public float Weight { get; set; }
    public string ImagePath { get; set; }
}

public class PythonResult
{
    [JsonProperty("error")]
    public string Error { get; set; }

    [JsonProperty("objects")]
    public List<DetectedObject> Objects { get; set; }

    [JsonProperty("success")]
    public bool? Success { get; set; }

    [JsonProperty("predicted_weight")]
    public float? PredictedWeight { get; set; }

    [JsonProperty("real_weight")]
    public float? RealWeight { get; set; }

    [JsonProperty("error_rate")]
    public float? ErrorRate { get; set; }

    [JsonProperty("confidence")]
    public float? Confidence { get; set; }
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