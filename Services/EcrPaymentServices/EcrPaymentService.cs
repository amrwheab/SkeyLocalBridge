using System.Diagnostics;
using System.Globalization;
using System.Text;
using SaaSLocalBridge.Models;
using SaaSLocalBridge.Services.EcrPaymentServices;

namespace SaaSLocalBridge.Services;

public class EcrPaymentService : IEcrPaymentService
{
    private readonly IConfiguration _configuration;

    public EcrPaymentService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task<EcrPaymentResponse> PayAsync(EcrPaymentRequest request,CancellationToken cancellationToken)
    {
        if (request.Amount <= 0)
        {
            return new EcrPaymentResponse
            {
                Resault = null,
                TransactionId = request.TransactionId ?? "",
                ErrorMessage = "Amount must be greater than zero"
            };
        }

        if (string.IsNullOrWhiteSpace(request.TransactionId))
        {
            return new EcrPaymentResponse
            {
                Resault = null,
                ErrorMessage = "TransactionId is required"
            };
        }

        
        var configuredExePath = _configuration["Ecr:ExePath"];
        var configuredDirPath = _configuration["Ecr:DirPath"];

        var exePath = ResolvePath(configuredExePath,Path.Combine("EcrApp", "x64", "EcrApp.exe"));

        var dirPath = !string.IsNullOrWhiteSpace(request.DirPath)
            ? ResolvePath(
                request.DirPath,
                Path.Combine("EcrApp", "x64", "Invoices"))
            : ResolvePath(
                configuredDirPath,
                Path.Combine("EcrApp", "x64", "Invoices"));

        if (!File.Exists(exePath))
        {
            return new EcrPaymentResponse
            {
                Resault = null,
                TransactionId = request.TransactionId,
                ErrorMessage =
                    $"EcrApp.exe not found in path: {exePath}. " +
                    $"Application base directory: {AppContext.BaseDirectory}"
            };
        }

        try
        {
            Directory.CreateDirectory(dirPath);
        }
        catch (Exception ex)
        {
            return new EcrPaymentResponse
            {
                Resault = null,
                TransactionId = request.TransactionId,
                ErrorMessage =
                    $"Failed to create ECR invoices directory '{dirPath}'. " +
                    $"Error: {ex.Message}"
            };
        }
        var expectedFilePath = Path.Combine(dirPath, request.TransactionId);

        // مهم: نمسح الملف القديم عشان ما نقرأش response قديم
        if (File.Exists(expectedFilePath))
        {
            File.Delete(expectedFilePath);
        }

        // مهم: نسجل الملفات الموجودة قبل تشغيل الـ EXE
        // عشان لو البرنامج عمل ملف جديد باسم مختلف، نعرف نلقطه
        var filesBeforeRun = Directory.Exists(dirPath)
            ? Directory.GetFiles(dirPath).ToHashSet(StringComparer.OrdinalIgnoreCase)
            : new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var arguments = BuildArguments(request, dirPath);
        var fullCommandForLog = $"\"{exePath}\" {arguments}";

        var startInfo = new ProcessStartInfo
        {
            FileName = exePath,
            Arguments = arguments,
            WorkingDirectory = Path.GetDirectoryName(exePath)!,
            UseShellExecute = false,
            CreateNoWindow = true,

            // مهم:
            // لا تعمل Redirect عشان الـ API ما يستناش الـ EXE يخلص
            RedirectStandardOutput = false,
            RedirectStandardError = false
        };

        using var process = new Process
        {
            StartInfo = startInfo
        };

        var processStartedAtUtc = DateTime.UtcNow;

        try
        {
            process.Start();
        }
        catch (Exception ex)
        {
            return new EcrPaymentResponse
            {
                Resault = null,
                TransactionId = request.TransactionId,
                Command = fullCommandForLog,
                ErrorMessage = $"Failed to start EcrApp.exe. Error: {ex.Message}"
            };
        }

        /*
         request.Wait = 60 هنا maximum فقط.
         لو الملف ظهر وفيه text بعد 3 ثواني، الكود يرجع بعد 3 ثواني.
         لو الملف مش هيظهر أو هيفضل فاضي، هيكمل لحد request.Wait.
        */
        var responseFilePath = await WaitForResponseFileWithTextAsync(
            dirPath,
            request.TransactionId,
            filesBeforeRun,
            processStartedAtUtc,
            TimeSpan.FromSeconds(request.Wait),
            cancellationToken);

        if (responseFilePath == null)
        {
            return new EcrPaymentResponse
            {
                Resault = null,
                TransactionId = request.TransactionId,
                Command = fullCommandForLog,
                FilePath = expectedFilePath,
                ErrorMessage = $"No response file with text was created for transaction {request.TransactionId}"
            };
        }

        var fileContent = await ReadFileTextAsync(responseFilePath, cancellationToken);

        return new EcrPaymentResponse
        {
            Resault = fileContent,
            TransactionId = request.TransactionId,
            Command = fullCommandForLog,
            FilePath = responseFilePath,
            FileContent = fileContent,
            ErrorMessage = null
        };
    }

    private static string ResolvePath(string? configuredPath, string defaultRelativePath)
    {
        var path = string.IsNullOrWhiteSpace(configuredPath) ? defaultRelativePath : configuredPath.Trim();

        // لو المسار Absolute مثل D:\EcrApp، استخدمه كما هو.
        if (Path.IsPathRooted(path))
        {
            return Path.GetFullPath(path);
        }

        // لو Relative، اربطه بمكان تثبيت Windows Service.
        return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, path));
    }
    private static string BuildArguments(EcrPaymentRequest request, string dirPath)
    {
        var amount = request.Amount.ToString("0.00", CultureInfo.InvariantCulture);

        return string.Join(" ", new[]
        {
            Arg("-amt", amount),
            Arg("-counter", request.Counter.ToString(CultureInfo.InvariantCulture)),
            Arg("-trnsid", request.TransactionId),
            Arg("-wait", request.Wait.ToString(CultureInfo.InvariantCulture)),
            Arg("-faction", request.Faction),
            Arg("-dirpath", dirPath),
            Arg("-ip", request.Ip),
            Arg("-port", request.Port.ToString(CultureInfo.InvariantCulture)),
            Arg("-srvc_prvdr", request.ServiceProvider),
            Arg("-comPort", request.ComPort.ToString(CultureInfo.InvariantCulture)),
            Arg("-terminalId", request.TerminalId),
            Arg("-currencyCode", request.CurrencyCode),
            Arg("-tillerUserName", request.TillerUserName),
            Arg("-tillerFullName", request.TillerFullName),
            Arg("-merchantId", request.MerchantId),
            Arg("-stationName", request.StationName),
            Arg("-allowedPayments", request.AllowedPayments.ToString(CultureInfo.InvariantCulture)),
            Arg("-typeOfPayment", request.TypeOfPayment.ToString(CultureInfo.InvariantCulture)),
            Arg("-allowedInput", request.AllowedInput.ToString(CultureInfo.InvariantCulture)),
            Arg("-bankBkmId", request.BankBkmId.ToString(CultureInfo.InvariantCulture))
        });
    }

    private static string Arg(string name, string value)
    {
        return $"{name} {Quote(value)}";
    }

    private static string Quote(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return "\"\"";
        }

        if (value.Contains(' ') || value.Contains('\\') || value.Contains(':'))
        {
            return $"\"{value}\"";
        }

        return value;
    }

    private static async Task<string?> WaitForResponseFileWithTextAsync(
        string dirPath,
        string transactionId,
        HashSet<string> filesBeforeRun,
        DateTime processStartedAtUtc,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        var startedAtUtc = DateTime.UtcNow;
        var expectedFilePath = Path.Combine(dirPath, transactionId);

        while (DateTime.UtcNow - startedAtUtc < timeout)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var candidateFiles = GetCandidateFiles(
                dirPath,
                transactionId,
                expectedFilePath,
                filesBeforeRun,
                processStartedAtUtc);

            foreach (var file in candidateFiles)
            {
                var text = await TryReadFileTextAsync(file, cancellationToken);

                if (!string.IsNullOrWhiteSpace(text))
                {
                    return file;
                }
            }

            await Task.Delay(100, cancellationToken);
        }

        return null;
    }

    private static List<string> GetCandidateFiles(
        string dirPath,
        string transactionId,
        string expectedFilePath,
        HashSet<string> filesBeforeRun,
        DateTime processStartedAtUtc)
    {
        var result = new List<string>();

        // 1. الملف المتوقع بالظبط: C:\ecr\100008
        if (File.Exists(expectedFilePath))
        {
            result.Add(expectedFilePath);
        }

        if (!Directory.Exists(dirPath))
        {
            return result;
        }

        // 2. أي ملف يبدأ برقم transaction:
        // 100008.txt
        // 100008.err
        // 100008_response
        var transactionFiles = Directory
            .GetFiles(dirPath, transactionId + "*")
            .Where(File.Exists)
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .ToList();

        foreach (var file in transactionFiles)
        {
            if (!result.Contains(file, StringComparer.OrdinalIgnoreCase))
            {
                result.Add(file);
            }
        }

        // 3. أي ملف جديد اتعمل بعد تشغيل EcrApp.exe
        // عشان لو الفشل اتكتب في ملف باسم مختلف
        var newFiles = Directory
            .GetFiles(dirPath)
            .Where(file =>
            {
                if (filesBeforeRun.Contains(file))
                {
                    return false;
                }

                var lastWriteUtc = File.GetLastWriteTimeUtc(file);
                return lastWriteUtc >= processStartedAtUtc.AddSeconds(-1);
            })
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .ToList();

        foreach (var file in newFiles)
        {
            if (!result.Contains(file, StringComparer.OrdinalIgnoreCase))
            {
                result.Add(file);
            }
        }

        return result;
    }

    private static async Task<string?> TryReadFileTextAsync(
        string filePath,
        CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = new FileStream(
                filePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete);

            using var reader = new StreamReader(
                stream,
                Encoding.UTF8,
                detectEncodingFromByteOrderMarks: true);

            return await reader.ReadToEndAsync(cancellationToken);
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static async Task<string> ReadFileTextAsync(
        string filePath,
        CancellationToken cancellationToken)
    {
        var text = await TryReadFileTextAsync(filePath, cancellationToken);

        return text ?? "";
    }
}
