# SaaS Local Bridge

Small **.NET 8** (Windows) **minimal API** that listens on **http://127.0.0.1:6066** and exposes local capabilities to a browser or SaaS backend running on the same machine: printers, Stimulsoft reports (print / PDF), and pluggable local payments.

## Layout

- `Program.cs` — Kestrel, middleware, routes  
- `Models/` — `PrintRequest`, `PaymentRequest`, `PrinterDto`, enums, API shapes  
- `Services/` — printers, Stimulsoft reports, payments, file logging  
- `Middleware/` — localhost-only, API key, request logging, exception handling  
- `Reports/` — drop `.mrt` templates here (see `Reports/README.txt`)  
- `examples.http` — sample requests for REST clients  

## Configuration

Edit `appsettings.json` → `Bridge`:

| Setting | Purpose |
|--------|---------|
| `ApiKey` | Shared secret; clients must send it in `X-API-Key` (or `ApiKeyHeader`) |
| `ApiKeyHeader` | Header name (default `X-API-Key`) |
| `ReportsPath` | Folder for `.mrt` files (default `Reports`) |
| `LogsPath` | Daily log files `bridge-yyyyMMdd.log` |
| `PdfOutputPath` | PDF output folder when `printType` is `2` |

The app binds to **127.0.0.1:6066** in code (`Program.cs`). Only **loopback** clients are accepted.

## Run (development)

```bash
dotnet run --project SaaSLocalBridge
```

## Publish as a single Windows EXE

Framework-dependent (requires .NET 8 runtime on the PC):

```bash
dotnet publish -c Release -r win-x64 -p:PublishSingleFile=true --self-contained false -o ./publish
```

Self-contained (larger, no separate runtime install):

```bash
dotnet publish -c Release -r win-x64 -p:PublishSingleFile=true --self-contained true -o ./publish
```

Copy the `Reports` folder next to the published EXE (or set `ReportsPath` to an absolute path). Stimulsoft may ship native dependencies; if single-file startup fails, try adding `-p:IncludeAllContentForSelfExtract=true` or publish without `PublishSingleFile`.

## Endpoints

All endpoints require:

- Connection from **localhost**  
- Header: `X-API-Key: <your ApiKey>`  

| Method | Path | Description |
|--------|------|-------------|
| GET | `/` | Service metadata |
| GET | `/printers` | Installed printers (`PrinterDto[]`) |
| POST | `/print` | Stimulsoft: print or export PDF (`PrintRequest`) |
| POST | `/payment` | Local payment (`PaymentRequest`) |

### `PrintRequest` JSON

- `printerName` — required when `printType` is `1`  
- `reportName` — template file name **without** `.mrt` under `ReportsPath`  
- `data` — JSON object/array passed into the report (see `Reports/README.txt`)  
- `printType` — `1` = print to printer, `2` = export PDF only  

### `PaymentRequest` JSON

- `provider` — `fawry` or `mock` (add more by implementing `IPaymentProvider` and registering it in `Program.cs`)  
- `amount` — must be &gt; 0  
- `metadata` — optional JSON for your provider  

## Stimulsoft

Uses NuGet package **Stimulsoft.Reports.Engine.NetCore**. Production use normally requires a **Stimulsoft license**; trial mode may add watermarks.

## Security notes

- This is **not** a public API: it is meant for **local** automation.  
- Rotate `ApiKey` per deployment; restrict OS user access to the EXE and config.  
- A web page on the **internet** cannot call `127.0.0.1` on the user’s PC; typical patterns are a **desktop shell**, **installed helper**, or **same-machine** browser context calling the bridge.  

## Example requests

See `examples.http` for copy-paste samples (printer list, print, payment).
