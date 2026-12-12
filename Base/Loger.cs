using System;
using System.IO;

namespace Nothing.Loger
{
    public class LoggerDevice(bool logActive = true, string bytesLogDirectory = null)
    {
        private readonly DateTime _startTime = DateTime.UtcNow;
        private DateTime _lastEvent;
        private readonly bool _logActivate = logActive;
        private readonly string _bytesLogDirectory = bytesLogDirectory
            ?? Path.Combine(AppContext.BaseDirectory, "logs", "bytes");

        public void Error(Object obj, Exception ex, string? comment=null)
        {
            if (comment == null) Console.Write($"[{DateTime.UtcNow - _startTime} / {DateTime.UtcNow - _lastEvent} : {obj.GetType().FullName}]\n\n==> {ex} <==" + "\n");
            else Console.Write($"[{DateTime.UtcNow - _startTime} / {DateTime.UtcNow - _lastEvent} : {obj.GetType().FullName}]\n{comment}\n==> {ex}\n");
            _lastEvent = DateTime.UtcNow;
        }

        public void Log(object obj, string message)
        {
            if (_logActivate) Console.Write($"[{DateTime.UtcNow - _startTime} / {DateTime.UtcNow - _lastEvent} : {obj.GetType().FullName}] {message}" + "\n");
            _lastEvent = DateTime.UtcNow;
        }

        public void LogBytes(object obj, string fileName, byte[] data)
        {
            if (!_logActivate) return;
            if (data is null) return;

            try
            {
                Directory.CreateDirectory(_bytesLogDirectory);

                var safeName = Path.GetFileName(string.IsNullOrWhiteSpace(fileName)
                    ? $"bytes_{DateTime.Now:yyyyMMdd_HHmmss_fff}.bin"
                    : fileName);

                var path = Path.Combine(_bytesLogDirectory, safeName);
                if (File.Exists(path))
                {
                    var baseName = Path.GetFileNameWithoutExtension(safeName);
                    var ext      = Path.GetExtension(safeName);
                    var i = 1;
                    do
                    {
                        path = Path.Combine(_bytesLogDirectory, $"{baseName}_{i}{ext}");
                        i++;
                    } while (File.Exists(path));
                }

                File.WriteAllBytes(path, data);
                Console.Write($"[{obj.GetType().FullName}] bytes({data.Length}) -> {path}\n");
            }
            catch (Exception ex)
            {
                Error(obj, ex);
            }
        }
    }
}
