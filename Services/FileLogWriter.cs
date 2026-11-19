using Microsoft.Extensions.Options;

namespace SaaSLocalBridge.Services;

public class FileLogWriter
{
    private readonly string _directory;
    private readonly object _lock = new();

    public FileLogWriter(IHostEnvironment env, IOptions<BridgeOptions> options)
    {
        var path = options.Value.LogsPath;
        _directory = Path.IsPathRooted(path)
            ? path
            : Path.Combine(env.ContentRootPath, path);
        Directory.CreateDirectory(_directory);
    }

    public void Write(string category, string message, Exception? ex = null)
    {
        var line = $"{DateTimeOffset.Now:O}\t{category}\t{message}";
        if (ex != null)
            line += $"\t{ex}";
        line += Environment.NewLine;
        var file = Path.Combine(_directory, $"bridge-{DateTime.UtcNow:yyyyMMdd}.log");
        lock (_lock)
            File.AppendAllText(file, line);
    }
}
