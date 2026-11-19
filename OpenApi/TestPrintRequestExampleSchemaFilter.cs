using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using SaaSLocalBridge.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace SaaSLocalBridge.OpenApi;

public sealed class TestPrintRequestExampleSchemaFilter : ISchemaFilter
{
    public void Apply(OpenApiSchema schema, SchemaFilterContext context)
    {
        if (context.Type != typeof(TestPrintRequest))
            return;

        schema.Example = new OpenApiObject
        {
            ["printerName"] = new OpenApiString("Microsoft Print to PDF")
        };
    }
}
