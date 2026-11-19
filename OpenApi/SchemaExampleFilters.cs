using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using SaaSLocalBridge.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace SaaSLocalBridge.OpenApi;

public sealed class PrintRequestExampleSchemaFilter : ISchemaFilter
{
    public void Apply(OpenApiSchema schema, SchemaFilterContext context)
    {
        if (context.Type != typeof(PrintRequest))
            return;

        schema.Example = new OpenApiObject
        {
            ["printerName"] = new OpenApiString("Microsoft Print to PDF"),
            ["reportName"] = new OpenApiString("Invoice.mrt"),
            ["data"] = new OpenApiObject
            {
                ["Invoice"] = new OpenApiArray
                {
                    new OpenApiObject
                    {
                        ["InvoiceNo"] = new OpenApiString("INV-2026-000125"),
                        ["InvoiceDate"] = new OpenApiString("2026-05-10T11:30:00"),
                        ["CustomerName"] = new OpenApiString("Walk-in Customer"),
                        ["SubTotal"] = new OpenApiDouble(70.00),
                        ["TaxTotal"] = new OpenApiDouble(12.90),
                        ["GrandTotal"] = new OpenApiDouble(98.90),
                        ["QrText"] = new OpenApiString("ARlVbHRpbWF0ZSBTb2x1dGlvbnMCDzMwMDAwMDAwMDAwMDAwMw=="),
                        ["LogoBase64"] = new OpenApiNull()
                    }
                },
                ["InvoiceItems"] = new OpenApiArray
                {
                    new OpenApiObject
                    {
                        ["LineId"] = new OpenApiInteger(1),
                        ["LineNo"] = new OpenApiInteger(1),
                        ["ItemCode"] = new OpenApiString("BRG-001"),
                        ["ItemNameAr"] = new OpenApiString("برجر لحم"),
                        ["Quantity"] = new OpenApiInteger(2),
                        ["UnitPrice"] = new OpenApiDouble(35.00),
                        ["NetAmount"] = new OpenApiDouble(80.50)
                    },
                    new OpenApiObject
                    {
                        ["LineId"] = new OpenApiInteger(2),
                        ["LineNo"] = new OpenApiInteger(2),
                        ["ItemCode"] = new OpenApiString("PIZ-001"),
                        ["ItemNameAr"] = new OpenApiString("بيتزا دجاج"),
                        ["Quantity"] = new OpenApiInteger(1),
                        ["UnitPrice"] = new OpenApiDouble(45.00),
                        ["NetAmount"] = new OpenApiDouble(51.75)
                    }
                },
                ["InvoiceItemOptions"] = new OpenApiArray
                {
                    new OpenApiObject
                    {
                        ["LineId"] = new OpenApiInteger(1),
                        ["OptionGroupNameAr"] = new OpenApiString("درجة التسوية"),
                        ["OptionNameAr"] = new OpenApiString("وسط"),
                        ["PriceImpact"] = new OpenApiDouble(0.00)
                    }
                }
            },
            ["printType"] = new OpenApiInteger((int)PrintType.Print)
        };
    }
}

public sealed class PaymentRequestExampleSchemaFilter : ISchemaFilter
{
    public void Apply(OpenApiSchema schema, SchemaFilterContext context)
    {
        if (context.Type != typeof(PaymentRequest))
            return;

        schema.Example = new OpenApiObject
        {
            ["provider"] = new OpenApiString("mock"),
            ["amount"] = new OpenApiDouble(99.9),
            ["metadata"] = new OpenApiObject
            {
                ["orderId"] = new OpenApiString("ORD-1001")
            }
        };
    }
}
