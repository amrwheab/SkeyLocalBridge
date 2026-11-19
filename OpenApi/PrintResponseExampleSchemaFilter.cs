using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using SaaSLocalBridge.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace SaaSLocalBridge.OpenApi;

public sealed class PrintResponseExampleSchemaFilter : ISchemaFilter
{
    public void Apply(OpenApiSchema schema, SchemaFilterContext context)
    {
        if (context.Type != typeof(PrintResponse))
            return;

        schema.Example = new OpenApiObject
        {
            ["success"] = new OpenApiBoolean(true)
        };
    }
}
