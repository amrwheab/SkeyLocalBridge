using System.Drawing;
using System.Drawing.Printing;
using System.Data;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using PDFtoImage;
using SaaSLocalBridge.Helpers;
using SaaSLocalBridge.Models;
using SkiaSharp;
using Stimulsoft.Report;
namespace SaaSLocalBridge.Services;

public class PrintService : IPrintService
{
    private readonly IHostEnvironment _env;
    private readonly BridgeOptions _options;

    public PrintService(IHostEnvironment env, IOptions<BridgeOptions> options)
    {
        _env = env;
        _options = options.Value;
    }

    public Task<PrintResponse> PrintReportAsync(PrintRequest request, CancellationToken cancellationToken = default) =>
        RunPrintAsync(request, usePdfPipeline: false, cancellationToken);

    public Task<PrintResponse> PrintPdfAsync(PrintRequest request, CancellationToken cancellationToken = default) =>
        RunPrintAsync(request, usePdfPipeline: true, cancellationToken);

    private Task<PrintResponse> RunPrintAsync(PrintRequest request, bool usePdfPipeline, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.ReportName))
            return Task.FromResult(new PrintResponse { Success = false, Message = "Report name is required." });

        try
        {
            ct.ThrowIfCancellationRequested();
            return Task.Run(
                () =>
                {
                    try
                    {
                        return WindowsPrintSession.Run(() => ExecutePrint(request, usePdfPipeline, ct));
                    }
                    catch (OperationCanceledException)
                    {
                        return new PrintResponse
                        {
                            Success = false,
                            Message = "The print operation was cancelled."
                        };
                    }
                    catch (Exception ex)
                    {
                        return new PrintResponse
                        {
                            Success = false,
                            Message = ex.ToString()
                        };
                    }
                },
                ct);
        }
        catch (OperationCanceledException)
        {
            return Task.FromResult(new PrintResponse
            {
                Success = false,
                Message = "The print operation was cancelled."
            });
        }
        catch (Exception ex)
        {
            return Task.FromResult(new PrintResponse
            {
                Success = false,
                Message = ex.ToString()
            });
        }
    }

    private PrintResponse ExecutePrint(PrintRequest request, bool usePdfPipeline, CancellationToken ct)
    {
        var printerName = string.IsNullOrWhiteSpace(request.PrinterName)
            ? new PrinterSettings().PrinterName
            : request.PrinterName.Trim();

        if (string.IsNullOrWhiteSpace(printerName))
        {
            return new PrintResponse
            {
                Success = false,
                Message = "No printer specified and no default printer found on the system."
            };
        }

        var path = Path.Combine(_env.ContentRootPath, _options.ReportsPath, request.ReportName);
        if (!File.Exists(path))
            return new PrintResponse { Success = false, Message = $"Report not found: {path}" };

        var reportsDirectory = Path.Combine(
            _env.ContentRootPath,
            _options.ReportsPath);

        var report = PrintHelper.GetReport(
            request.ReportName,
            PathName: reportsDirectory);

        if (report is null)
        {
            throw new InvalidOperationException(
                $"PrintHelper.GetReport returned null for report: {request.ReportName}");
        }

        if (request.Data is
            {
                ValueKind: not JsonValueKind.Null
                and not JsonValueKind.Undefined
            } el)
        {
            var node = JsonNode.Parse(el.GetRawText());

            if (node is not null)
            {
                var dataNode = node["data"] ?? node;
                RegisterReportData(report, dataNode);
            }
        }

        ct.ThrowIfCancellationRequested();

        report.Render(false);

        if (!report.IsRendered)
        {
            throw new InvalidOperationException(
                $"The report '{request.ReportName}' could not be rendered.");
        }

        if (report.RenderedPages is null ||
            report.RenderedPages.Count == 0)
        {
            throw new InvalidOperationException(
                $"The report '{request.ReportName}' was rendered without printable pages.");
        }

        if (usePdfPipeline)
        {
            using var pdfMs = new MemoryStream();

            report.ExportDocument(
                StiExportFormat.Pdf,
                pdfMs);

            var bytes = pdfMs.ToArray();

            if (bytes.Length == 0)
            {
                throw new InvalidOperationException(
                    "Stimulsoft exported an empty PDF.");
            }

            PrintPdfBytes(printerName, bytes);
        }
        else
        {
            var settings = new PrinterSettings
            {
                PrinterName = printerName,
                PrintRange = PrintRange.AllPages
            };

            if (!settings.IsValid)
            {
                throw new InvalidOperationException(
                    $"Printer '{printerName}' is not installed or unavailable.");
            }

            settings.DefaultPageSettings.Landscape = false;

            report.Print(
                showPrintDialog: false,
                printerSettings: settings);
        }

        return new PrintResponse { Success = true };
    }
    private static void PrintPdfBytes(
        string printerName,
        byte[] pdfBytes)
    {
        if (string.IsNullOrWhiteSpace(printerName))
        {
            throw new ArgumentException(
                "Printer name is required.",
                nameof(printerName));
        }

        if (pdfBytes is null || pdfBytes.Length == 0)
        {
            throw new ArgumentException(
                "PDF content is empty.",
                nameof(pdfBytes));
        }

        using var printDoc = new PrintDocument();

        printDoc.PrinterSettings.PrinterName = printerName.Trim();

        if (!printDoc.PrinterSettings.IsValid)
        {
            throw new InvalidOperationException(
                $"Printer '{printerName}' is not installed or unavailable.");
        }

        printDoc.PrintController = new StandardPrintController();

        // مهم جدًا لطابعة 80 مم
        printDoc.OriginAtMargins = false;

        printDoc.DefaultPageSettings.Margins =
            new Margins(
                left: 0,
                right: 0,
                top: 0,
                bottom: 0);

        printDoc.DefaultPageSettings.Landscape = false;

        // PaperSize يستخدم 1/100 من البوصة
        // 80 مم = تقريبًا 315
        printDoc.DefaultPageSettings.PaperSize =
            new PaperSize(
                "Roll Paper 80mm",
                width: 315,
                height: 1169); // 297 مم

        var pages = Conversion
            .ToImages(
                pdfBytes,
                password: null,
                options: new RenderOptions())
            .ToList();

        if (pages.Count == 0)
        {
            throw new InvalidOperationException(
                "The PDF contains no printable pages.");
        }

        var index = 0;

        try
        {
            printDoc.PrintPage += (_, e) =>
            {
                if (index >= pages.Count)
                {
                    e.HasMorePages = false;
                    return;
                }

                if (e.Graphics is null)
                {
                    throw new InvalidOperationException(
                        "Printer graphics surface is unavailable.");
                }

                var page = pages[index];

                using var bmp = SkBitmapToBitmap(page);

                /*
                 * لا نستخدم MarginBounds.
                 * نستخدم المساحة القابلة للطباعة ونملأ عرض الورقة.
                 */
                var printableArea = e.PageSettings.PrintableArea;

                var targetWidth = printableArea.Width;

                var scale =
                    targetWidth / bmp.Width;

                var targetHeight =
                    bmp.Height * scale;

                var destinationRectangle = new RectangleF(
                    printableArea.Left,
                    printableArea.Top,
                    targetWidth,
                    targetHeight);

                e.Graphics.DrawImage(
                    bmp,
                    destinationRectangle);

                index++;

                e.HasMorePages =
                    index < pages.Count;
            };

            printDoc.Print();
        }
        finally
        {
            foreach (var page in pages)
            {
                page.Dispose();
            }
        }
    }
    private static Bitmap SkBitmapToBitmap(SKBitmap sk)
    {
        using var image = SKImage.FromBitmap(sk);

        using var data = image.Encode(
            SKEncodedImageFormat.Png,
            100);

        using var ms =
            new MemoryStream(data.ToArray());

        using var temporaryBitmap =
            new Bitmap(ms);

        return new Bitmap(temporaryBitmap);
    }

    /// <summary>
    /// Registers JSON bound to the report: flat scalar objects as a single <c>data</c> table (legacy),
    /// or one Stimulsoft data source per top-level array/object key (e.g. Invoice, InvoiceItems).
    /// </summary>
    private static void RegisterReportData(StiReport report, JsonNode rootDataNode)
    {
        if (rootDataNode is JsonArray arrTop)
        {
            report.RegData("data", BuildDataTable("data", arrTop));
            report.Dictionary.Synchronize();
            return;
        }

        if (rootDataNode is not JsonObject obj)
        {
            report.Dictionary.Synchronize();
            return;
        }

        var needsMultiSource = obj.Any(kv => kv.Value is JsonArray or JsonObject);

        if (!needsMultiSource)
        {
            report.RegData("data", BuildDataTable("data", obj));
            report.Dictionary.Synchronize();
            return;
        }

        DataTable? scalarTable = null;
        DataRow? scalarRow = null;

        foreach (var kv in obj)
        {
            switch (kv.Value)
            {
                case JsonArray ja:
                    report.RegData(kv.Key, BuildDataTable(kv.Key, ja));
                    break;
                case JsonObject jo:
                    report.RegData(kv.Key, BuildDataTable(kv.Key, jo));
                    break;
                default:
                    scalarTable ??= new DataTable("data");
                    scalarRow ??= scalarTable.NewRow();
                    if (!scalarTable.Columns.Contains(kv.Key))
                        scalarTable.Columns.Add(kv.Key, typeof(object));
                    scalarRow[kv.Key] = JsonNodeToClr(kv.Value) ?? DBNull.Value;
                    break;
            }
        }

        if (scalarTable is not null && scalarRow is not null)
        {
            scalarTable.Rows.Add(scalarRow);
            report.RegData("data", scalarTable);
        }

        report.Dictionary.Synchronize();
    }

    private static DataTable BuildDataTable(string tableName, JsonNode dataNode)
    {
        var table = new DataTable(tableName);

        if (dataNode is JsonObject single)
        {
            AddColumnsFromObject(table, single);
            AddRowFromObject(table, single);
            return table;
        }

        if (dataNode is JsonArray array && array.Count > 0)
        {
            var firstObj = array.FirstOrDefault(x => x is JsonObject) as JsonObject;
            if (firstObj is null)
                return table;

            AddColumnsFromObject(table, firstObj);

            foreach (var item in array.OfType<JsonObject>())
            {
                AddRowFromObject(table, item);
            }
        }

        return table;
    }

    private static void AddColumnsFromObject(DataTable table, JsonObject obj)
    {
        foreach (var kv in obj)
        {
            if (!table.Columns.Contains(kv.Key))
                table.Columns.Add(kv.Key, typeof(object));
        }
    }

    private static void AddRowFromObject(DataTable table, JsonObject obj)
    {
        var row = table.NewRow();
        foreach (DataColumn col in table.Columns)
        {
            var value = JsonNodeToClr(obj[col.ColumnName]);
            row[col.ColumnName] = value ?? DBNull.Value;
        }

        table.Rows.Add(row);
    }

    private static object? JsonNodeToClr(JsonNode? node)
    {
        if (node is null)
            return null;

        if (node is JsonValue value)
        {
            if (value.TryGetValue<bool>(out var b)) return b;
            if (value.TryGetValue<int>(out var i)) return i;
            if (value.TryGetValue<long>(out var l)) return l;
            if (value.TryGetValue<decimal>(out var m)) return m;
            if (value.TryGetValue<double>(out var d)) return d;
            if (value.TryGetValue<DateTime>(out var dt)) return dt;
            if (value.TryGetValue<string>(out var s)) return s;
        }

        return node.ToJsonString(new JsonSerializerOptions { WriteIndented = false });
    }

    public Task<PrintResponse> PrintTestAsync(TestPrintRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.PrinterName))
            return Task.FromResult(new PrintResponse { Success = false, Message = "Printer name is required." });

        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.Run(
                () =>
                {
                    try
                    {
                        return WindowsPrintSession.Run(() =>
                        {
                            using var pd = new PrintDocument();
                            pd.PrinterSettings.PrinterName = request.PrinterName;
                            pd.PrintController = new StandardPrintController();
                            pd.PrintPage += (_, e) =>
                            {
                                e.Graphics?.DrawString(
                                    $"Test print — SaaS Local Bridge{Environment.NewLine}{DateTime.Now:O}",
                                    new Font(FontFamily.GenericMonospace, 12f),
                                    Brushes.Black,
                                    e.MarginBounds,
                                    StringFormat.GenericDefault);
                                e.HasMorePages = false;
                            };
                            pd.Print();
                            return new PrintResponse { Success = true };
                        });
                    }
                    catch (Exception ex)
                    {
                        return new PrintResponse { Success = false, Message = ex.Message };
                    }
                },
                cancellationToken);
        }
        catch (Exception ex)
        {
            return Task.FromResult(new PrintResponse { Success = false, Message = ex.Message });
        }
    }
}
