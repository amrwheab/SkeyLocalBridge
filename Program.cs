using System.Text.Json.Serialization;
using Microsoft.Extensions.FileProviders;
using Microsoft.OpenApi.Models;
using SaaSLocalBridge.Hubs;
using SaaSLocalBridge.Middleware;
using SaaSLocalBridge.Models;
using SaaSLocalBridge.OpenApi;
using SaaSLocalBridge.Services;
using SaaSLocalBridge.Services.EcrPaymentServices;

Directory.SetCurrentDirectory(AppContext.BaseDirectory);

Stimulsoft.Drawing.Graphics.GraphicsEngine =
    Stimulsoft.Drawing.GraphicsEngine.Gdi;
Stimulsoft.Report.StiOptions.Engine.HideMessages = true;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseWindowsService(options =>
{
    options.ServiceName = "SaaSLocalBridgeService";
});

builder.WebHost.ConfigureKestrel(serverOptions =>
{
    serverOptions.ListenLocalhost(6066, listenOptions =>
    {
        var certPath = Path.Combine(AppContext.BaseDirectory, "localhost.pfx");
        listenOptions.UseHttps(certPath, "123456");
    });
});

builder.Services.Configure<BridgeOptions>(builder.Configuration.GetSection(BridgeOptions.SectionName));

var allowedOrigins = builder.Configuration.GetSection("Bridge:AllowedOrigins").Get<string[]>()
    ?? [];

builder.Services.AddCors(options =>
{
    options.AddPolicy("SaaS", policy =>
    {
        var allowAnyOrigin = allowedOrigins.Length == 0
            || allowedOrigins.Any(origin => origin == "*");

        // Reflect the request Origin instead of '*'. Chromium rejects
        // Access-Control-Allow-Origin: * for localhost / private-network preflights.
        if (allowAnyOrigin)
            policy.SetIsOriginAllowed(_ => true);
        else
            policy.WithOrigins(allowedOrigins);

        policy.AllowAnyMethod().AllowAnyHeader();
    });
});

builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    o.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
});

builder.Services.AddSingleton<FileLogWriter>();
builder.Services.AddSingleton<IPrinterService, PrinterService>();
builder.Services.AddSingleton<IPrintService, PrintService>();
builder.Services.AddSingleton<IEcrPaymentService, EcrPaymentService>();
builder.Services.AddSingleton<IPaymentProvider, MockPaymentProvider>();
builder.Services.AddSingleton<IPaymentProvider, FawryPaymentProvider>();
builder.Services.AddSingleton<PaymentOrchestrator>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "SaaS Local Bridge",
        Version = "1.0",
        Description =
            "Local bridge for printers, Stimulsoft reports (direct print or in-memory PDF to printer), test receipt, and payments. All API calls require the configured API key header (see appsettings.json → Bridge)."
    });
    options.SchemaFilter<EnumAsStringSchemaFilter>();
    options.SchemaFilter<PrintRequestExampleSchemaFilter>();
    options.SchemaFilter<PrintResponseExampleSchemaFilter>();
    options.SchemaFilter<TestPrintRequestExampleSchemaFilter>();
    options.SchemaFilter<PaymentRequestExampleSchemaFilter>();

    var headerName = builder.Configuration["Bridge:ApiKeyHeader"] ?? "X-API-Key";
    options.AddSecurityDefinition("ApiKey", new OpenApiSecurityScheme
    {
        Description = $"API key sent in header **{headerName}** (same value as `Bridge:ApiKey` in appsettings).",
        Name = headerName,
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "ApiKey" }
            },
            Array.Empty<string>()
        }
    });
});
builder.Services.AddSignalR();

var app = builder.Build();

app.Use(async (context, next) =>
{
    context.Response.OnStarting(static state =>
    {
        var httpContext = (HttpContext)state!;
        if (httpContext.Request.Headers.ContainsKey("Access-Control-Request-Private-Network"))
        {
            httpContext.Response.Headers["Access-Control-Allow-Private-Network"] = "true";
        }

        return Task.CompletedTask;
    }, context);

    await next();
});
app.UseCors("SaaS");
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseMiddleware<LocalhostOnlyMiddleware>();

//if (app.Environment.IsDevelopment())
//{
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "SaaS Local Bridge v1");
    options.RoutePrefix = "swagger";
});
//}

app.UseMiddleware<ApiKeyMiddleware>();

var contentRoot = app.Environment.ContentRootPath;
var imagesStatic = Path.Combine(contentRoot, "StaticFiles", "Images");
Directory.CreateDirectory(imagesStatic);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(imagesStatic),
    RequestPath = "/static/images"
});

app.UseMiddleware<RequestLoggingMiddleware>();

app.MapControllers();

app.MapHub<PrintHub>("/hubs/print");

app.Run();