namespace SaaSLocalBridge.Services;

public class BridgeOptions
{
    public const string SectionName = "Bridge";

    public string ApiKey { get; set; } = string.Empty;
    public string ApiKeyHeader { get; set; } = "X-API-Key";
    /// <summary>
    /// Browser origins allowed to call the local bridge. Use ["*"] (or empty) to echo any Origin.
    /// Do not use AllowAnyOrigin() — Chromium rejects Access-Control-Allow-Origin: * for localhost/PNA.
    /// </summary>
    public string[] AllowedOrigins { get; set; } = ["*"];
    /// <summary>Folder containing .mrt templates (default: StaticFiles/Reports).</summary>
    public string ReportsPath { get; set; } = "StaticFiles/Reports";
    public string LogsPath { get; set; } = "logs";
    /// <summary>Base folder for image files referenced by reports (default: StaticFiles/Images).</summary>
    public string ImagesPath { get; set; } = "StaticFiles/Images";
}
