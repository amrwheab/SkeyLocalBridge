using Microsoft.AspNetCore.SignalR;
using SaaSLocalBridge.Models;
using SaaSLocalBridge.Services;

namespace SaaSLocalBridge.Hubs
{
  public class PrintHub : Hub
  {
    private readonly IPrintService _printService;
    public PrintHub(IPrintService printService) => _printService = printService;
    public async Task<PrintResponse> ProcessPrint(PrintRequest dto)
    {
      var result = await _printService.PrintReportAsync(dto);
      return result;
    }
  }
}