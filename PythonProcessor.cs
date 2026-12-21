using CVI;
using Emgu.CV;
using Emgu.CV.Structure;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

public sealed class PythonProcessor : IDisposable
{
    private Process _process;
    private readonly string _scriptPath;
    private readonly SemaphoreSlim _semaphore = new SemaphoreSlim(1, 1);
    private readonly StreamWriter _logWriter;
    private readonly ManualResetEventSlim _readyEvent = new ManualResetEventSlim(false);
    private readonly StringBuilder _stderr = new StringBuilder();
    private bool _isDisposed;
    private const int TimeoutSeconds = 45;

    public PythonProcessor(string scriptPath)
    {
        _scriptPath = Path.GetFullPath(scriptPath);
        Directory.SetCurrentDirectory(Path.GetDirectoryName(_scriptPath));
        _logWriter = new StreamWriter("python_log.txt", true) { AutoFlush = true };
        try { StartPythonProcess(); }
        catch { _logWriter.Dispose(); throw; }
    }

    private void StartPythonProcess()
    {
        try
        {
            _readyEvent.Reset();
            lock (_stderr) _stderr.Clear();
            string python = FindPythonExecutable();
            _logWriter.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] Starting Python process ({python})...");

            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = python,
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
            process.Exited += (sender, e) =>
            {
                if (!_isDisposed) _logWriter.WriteLine($"[WARNING] {DateTime.Now:HH:mm:ss.fff} - Process exited");
            };
            process.ErrorDataReceived += (sender, e) =>
            {
                if (string.IsNullOrEmpty(e.Data)) return;
                lock (_stderr) _stderr.AppendLine(e.Data);
                _logWriter.WriteLine($"[FROM PYTHON] {e.Data}");
            };
            _process = process;
            process.Start();
            process.BeginErrorReadLine();
            Task.Run(() => WaitForReadySignal(process));

            if (!_readyEvent.Wait(TimeSpan.FromSeconds(10)))
                throw new TimeoutException(WithStderrTail("Python process initialization timeout"));
            if (process.HasExited)
            {
                process.WaitForExit();
                throw new InvalidOperationException(WithStderrTail(
                    $"Python process exited before READY (exit code {process.ExitCode})."));
            }
            _logWriter.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] Python process ready");
        }
        catch (Exception ex)
        {
            _logWriter.WriteLine($"[CRITICAL] {DateTime.Now:HH:mm:ss.fff} - Start failed: {ex}");
            DisposeProcess();
            throw;
        }
    }

    private string FindPythonExecutable()
    {
        for (string dir = Path.GetDirectoryName(_scriptPath); dir != null; dir = Path.GetDirectoryName(dir))
        {
            string python = Path.Combine(dir, ".venv", "Scripts", "python.exe");
            if (File.Exists(python)) return python;
        }
        return "python";
    }

    private string WithStderrTail(string message)
    {
        lock (_stderr)
            return _stderr.Length == 0 ? message :
                $"{message}{Environment.NewLine}stderr:{Environment.NewLine}{_stderr}";
    }

    private void WaitForReadySignal(Process process)
    {
        try
        {
            string line;
            while ((line = process.StandardOutput.ReadLine()) != null)
            {
                _logWriter.WriteLine($"[PYTHON STDOUT] {line}");
                if (line.Trim() == "READY")
                {
                    _readyEvent.Set();
                    return;
                }
            }
            process.WaitForExit();
            _readyEvent.Set();
        }
        catch (Exception ex)
        {
            _logWriter.WriteLine($"[ERROR] Error reading stdout: {ex}");
            _readyEvent.Set();
        }
    }

    public async Task<PythonResult> ProcessFrameWithWeightAsync(Mat frame, float weight, CancellationToken ct)
    {
        await _semaphore.WaitAsync(ct);
        try
        {
            using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct))
            {
                timeout.CancelAfter(TimeSpan.FromSeconds(TimeoutSeconds));
                if (_process == null)
                    throw new InvalidOperationException("Python process is not running");

                byte[] image;
                using (var img = frame.ToImage<Bgr, byte>())
                    image = img.ToJpegData(85);

                var input = _process.StandardInput.BaseStream;
                await input.WriteAsync(BitConverter.GetBytes(weight), 0, 4, timeout.Token);
                await input.WriteAsync(BitConverter.GetBytes(image.Length), 0, 4, timeout.Token);
                await input.WriteAsync(image, 0, image.Length, timeout.Token);
                await input.FlushAsync(timeout.Token);
                _logWriter.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] Sent {image.Length} bytes with weight {weight}");

                string json = await _process.StandardOutput.ReadLineAsync().WithCancellation(timeout.Token);
                if (string.IsNullOrEmpty(json))
                    throw new Exception("Empty response from Python");
                _logWriter.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] Received response: {json}");
                return JsonConvert.DeserializeObject<PythonResult>(json);
            }
        }
        catch (Exception ex) when (!_isDisposed && !(ex is OperationCanceledException && ct.IsCancellationRequested))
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

    private void RestartPythonProcess()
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

    private void DisposeProcess()
    {
        var process = _process;
        _process = null;
        if (process == null) return;
        try
        {
            if (!process.HasExited)
            {
                try { process.Kill(); } catch { }
                process.WaitForExit(1000);
            }
        }
        catch (Exception ex)
        {
            _logWriter.WriteLine($"[WARNING] {DateTime.Now:HH:mm:ss.fff} - Dispose error: {ex}");
        }
        finally
        {
            process.Dispose();
        }
    }

    public void Dispose()
    {
        if (_isDisposed) return;
        _isDisposed = true;
        try
        {
            _logWriter.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] Disposing");
            DisposeProcess();
            _semaphore.Dispose();
            _logWriter.Dispose();
            _readyEvent.Dispose();
        }
        catch { }
    }
}

public static class TaskExtensions
{
    public static async Task<T> WithCancellation<T>(this Task<T> task, CancellationToken cancellationToken)
    {
        var cancelled = new TaskCompletionSource<bool>();
        using (cancellationToken.Register(s => ((TaskCompletionSource<bool>)s).TrySetResult(true), cancelled))
        {
            if (task != await Task.WhenAny(task, cancelled.Task))
                throw new OperationCanceledException(cancellationToken);
        }
        return await task;
    }
}

public class PythonResult
{
    [JsonProperty("error")] public string Error { get; set; }
    [JsonProperty("objects")] public List<DetectedObject> Objects { get; set; }
    [JsonProperty("success")] public bool? Success { get; set; }
    [JsonProperty("predicted_weight")] public float? PredictedWeight { get; set; }
    [JsonProperty("real_weight")] public float? RealWeight { get; set; }
    [JsonProperty("error_rate")] public float? ErrorRate { get; set; }
    [JsonProperty("confidence")] public float? Confidence { get; set; }
}

public class DetectedObject
{
    [JsonProperty("class")] public string Class { get; set; }
    [JsonProperty("confidence")] public float Confidence { get; set; }
    [JsonProperty("bbox")] public List<float> Bbox { get; set; }
}
