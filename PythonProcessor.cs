using CVI;
using Emgu.CV;
using Emgu.CV.Structure;
using Newtonsoft.Json;
using System;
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
    private int _timeoutSeconds = 45; // Увеличенный таймаут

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

                _logWriter.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] Starting Python process...");

                _process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "python",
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
                        StartPythonProcess();
                    }
                };

                _process.Start();
                _process.BeginErrorReadLine();

                // Ждем инициализации с таймаутом
                using (var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10)))
                {
                    var readyTask = _process.StandardOutput.ReadLineAsync();

                    try
                    {
                        // Синхронное ожидание с таймаутом
                        readyTask.Wait(cts.Token);

                        if (readyTask.Result?.Trim() != "READY")
                            throw new Exception("Invalid ready signal");
                    }
                    catch (OperationCanceledException)
                    {
                        throw new TimeoutException("Python process initialization timeout");
                    }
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
    // Добавить новый метод для непрерывной обработки
    public async Task<PythonResult> ProcessFrameContinuouslyAsync(Mat frame, CancellationToken ct)
    {
        await _semaphore.WaitAsync(ct);
        try
        {
            using (var cts = CancellationTokenSource.CreateLinkedTokenSource(ct))
            {
                cts.CancelAfter(TimeSpan.FromSeconds(_timeoutSeconds));

                byte[] imageData = frame.ToImage<Bgr, byte>().ToJpegData();
                string jsonResult;

                // Отправляем размер изображения
                string sizeHeader = $"{imageData.Length}\n";
                await _process.StandardInput.WriteAsync(sizeHeader);
                await _process.StandardInput.BaseStream.WriteAsync(imageData, 0, imageData.Length, cts.Token);
                await _process.StandardInput.WriteLineAsync();
                await _process.StandardInput.FlushAsync();

                // Читаем ответ
                var responseTask = _process.StandardOutput.ReadLineAsync();
                if (await Task.WhenAny(responseTask, Task.Delay(-1, cts.Token)) == responseTask)
                {
                    jsonResult = await responseTask;
                }
                else
                {
                    throw new TimeoutException($"No response after {_timeoutSeconds} seconds");
                }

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
    public async Task<(Bitmap ProcessedImage, string DetectedObjects)> ProcessImageAsync(Mat frame, CancellationToken ct)
    {
        await _semaphore.WaitAsync(ct);
        try
        {
            using (var cts = CancellationTokenSource.CreateLinkedTokenSource(ct))
            {
                cts.CancelAfter(TimeSpan.FromSeconds(_timeoutSeconds));

                byte[] imageData = frame.ToImage<Bgr, byte>().ToJpegData();
                string jsonResult;

                // Отправляем размер изображения
                string sizeHeader = $"{imageData.Length}\n";
                await _process.StandardInput.WriteAsync(sizeHeader);
                await _process.StandardInput.BaseStream.WriteAsync(imageData, 0, imageData.Length, cts.Token);
                await _process.StandardInput.WriteLineAsync(); // Финализируем передачу
                await _process.StandardInput.FlushAsync();

                _logWriter.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] Sent {imageData.Length} bytes");

                // Читаем ответ
                var responseTask = _process.StandardOutput.ReadLineAsync();
                if (await Task.WhenAny(responseTask, Task.Delay(-1, cts.Token)) == responseTask)
                {
                    jsonResult = await responseTask;
                }
                else
                {
                    throw new TimeoutException($"No response after {_timeoutSeconds} seconds");
                }

                if (string.IsNullOrEmpty(jsonResult))
                    throw new Exception("Empty response from Python");

                _logWriter.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] Received response");

                var result = JsonConvert.DeserializeObject<PythonResult>(jsonResult);
                if (result == null)
                    throw new Exception("Invalid JSON response");

                if (!string.IsNullOrEmpty(result.Error))
                    throw new Exception(result.Error);

                Bitmap processedImage = null;
                if (!string.IsNullOrEmpty(result.Image))
                {
                    try
                    {
                        byte[] bytes = Convert.FromBase64String(result.Image);
                        processedImage = new Bitmap(new MemoryStream(bytes));
                    }
                    catch
                    {
                        throw new Exception("Failed to decode image");
                    }
                }

                string objectsText = result.Objects?.Count > 0
                    ? string.Join("\n", result.Objects.Select(x => $"{x.Class} ({(x.Confidence * 100):F1}%)"))
                    : "No objects detected";

                return (processedImage, objectsText);
            }
        }
        catch (Exception ex) when (!(ex is OperationCanceledException))
        {
            _logWriter.WriteLine($"[ERROR] {DateTime.Now:HH:mm:ss.fff} - {ex.GetType().Name}: {ex.Message}");
            RestartPythonProcess();
            throw new Exception("Processing failed. Please try again.");
        }
        finally
        {
            _semaphore.Release();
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
        }
        catch (Exception ex)
        {
            _logWriter.WriteLine($"[WARNING] {DateTime.Now:HH:mm:ss.fff} - Dispose error: {ex}");
        }
        finally
        {
            _process = null;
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
        }
        catch { }
    }
}