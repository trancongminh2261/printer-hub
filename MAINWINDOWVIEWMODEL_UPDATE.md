# MainWindowViewModel - Long Polling Integration Guide

## Overview

**MainWindowViewModel** has been updated to use the new **long polling architecture** with `PrintPollingService` and `PrintCommandProcessor` instead of socket connections.

## What Changed

### ❌ Removed
- SignalR HubConnection and socket handling
- Old socket message processing
- Legacy long polling loop with HttpClient
- All SignalR-related using statements

### ✅ Added
- `PrintPollingService` - Background polling worker
- `PrintCommandProcessor` - Print processing service
- New event handlers for print commands
- Direct OrderInvoiceDataDto processing from PrintCommand.content_json

## Key Methods

### InitializePrintPolling()
Khởi tạo và bắt đầu long polling service.

**When to call:** On application startup
```csharp
// In your main window or app initialization
var viewModel = new MainWindowViewModel();
viewModel.Tenant = new Auth 
{ 
    BranchId = "1",
    SecretKey = "your-secret-key"
};
viewModel.InitializePrintPolling();
```

**What it does:**
1. Creates PrintCommandProcessor instance
2. Creates PrintPollingService with Tenant info
3. Subscribes to events (OnPrintCommandReceived, OnPrintStatusChanged)
4. Starts polling (default: every 5 seconds)

### StopPrintPolling()
Dừng polling gracefully.

**When to call:** On application close
```csharp
// In window closing event
viewModel.StopPrintPolling();
```

## Event Flow

```
PrintPollingService (Background Thread)
    ↓
GetPrintCommandsAsync() - Fetch from API every 5 seconds
    ↓
OnPrintCommandReceived event fires
    ↓
PrintPollingService_OnPrintCommandReceived() handler
    ↓
1. Log lệnh in
2. Show balloon notification
3. Call HandlePrintCommandAsync()
    ↓
HandlePrintCommandAsync() (Background)
    ↓
1. Get printer device for command
2. Lock printer (semaphore)
3. Call PrintCommandProcessor.ProcessPrintCommandAsync()
4. Release lock
    ↓
PrintCommandProcessor
    ↓
1. Parse content_json → OrderInvoiceDataDto
2. Generate template (Bill/Label/Kitchen)
3. Convert to image/ESC-POS
4. Send to printer
5. Update status on API
    ↓
OnPrintStatusChanged event fires
    ↓
PrintPollingService_OnPrintStatusChanged() handler
    ↓
Log result to UI
```

## Integration Points

### 1. Initialization (MainWindow.xaml.cs or App.xaml.cs)
```csharp
protected override void OnSourceInitialized(EventArgs e)
{
    base.OnSourceInitialized(e);
    
    // Initialize ViewModel
    var viewModel = this.DataContext as MainWindowViewModel;
    if (viewModel != null)
    {
        // Start polling
        viewModel.InitializePrintPolling();
    }
}
```

### 2. Cleanup (MainWindow.xaml.cs)
```csharp
protected override void OnClosed(EventArgs e)
{
    var viewModel = this.DataContext as MainWindowViewModel;
    viewModel?.StopPrintPolling();
    
    base.OnClosed(e);
}
```

### 3. Configuration
Update these properties in your Auth/Tenant object:
- `BranchId` - Branch ID for filtering commands
- `SecretKey` - API authorization token

### 4. TODO: Implement GetPrinterForCommandAsync()
This method needs to be implemented to fetch the PrinterDevice:

```csharp
private async Task<PrinterDevice> GetPrinterForCommandAsync(PrintCommand command)
{
    if (command?.printer_device_id.HasValue == true)
    {
        // Option 1: Fetch from API by printer_device_id
        // var printer = await _apiService.GetPrinterAsync(command.printer_device_id.Value);
        // return printer;
    }
    
    if (command?.station_id.HasValue == true)
    {
        // Option 2: Get default printer for station
        // var printer = await _apiService.GetStationPrinterAsync(command.station_id.Value);
        // return printer;
    }
    
    // Option 3: Use default printer
    // return GetDefaultPrinter();
    
    return null; // TODO: Implement
}
```

## Error Handling

Errors are logged via `LogToUI()` method which displays in the LogWriter RichTextBox:
- ❌ Red X icon for errors
- ℹ️ Blue info icon for normal messages

Errors include:
- Printer not found
- Printer lock timeout
- Print processing failure
- API errors

## Logging

All events are logged to UI with timestamp:
```
[HH:mm:ss] ✓ Long polling đã khởi động
[HH:mm:ss] Nhận lệnh in #100 - Loại: Hóa đơn
[HH:mm:ss] Đang in #100 trên USB-Printer-001
[HH:mm:ss] ✅ In #100 thành công
[HH:mm:ss] ❌ In #101 thất bại - Printer offline
```

## Configuration

Update in [Tenant/Auth class](../Models/Auth.cs):
```csharp
public class Auth
{
    public string BranchId { get; set; }        // Branch for polling
    public string SecretKey { get; set; }       // API token
}
```

Update in [PrintCommandProcessor.cs](../Utilities/PrintCommandProcessor.cs):
```csharp
_apiDomain = "https://your-real-api.com";
_updateStatusEndpoint = "/api/v1/print-commands/{id}/status";
```

## Known Issues & TODOs

### 1. GetPrinterForCommandAsync() - NOT IMPLEMENTED
Need to implement logic to fetch PrinterDevice from:
- printer_device_id in PrintCommand
- station_id to get default station printer
- Or use a default printer

### 2. Image/ESC-POS Conversion - TODO
In PrintCommandProcessor.cs, templates output as text (List<string>).
Need to convert to image or ESC-POS commands before sending to printer.

### 3. Printer Caching - OPTIONAL
Could cache PrinterDevice instances to avoid repeated API calls:
```csharp
private Dictionary<int, PrinterDevice> _printerCache = new();
```

## Performance Notes

- **Polling Interval**: 5 seconds (configurable in InitializePrintPolling)
- **Print Lock**: 20 second timeout per printer
- **Semaphore**: Ensures sequential printing per printer, parallel across printers
- **Background Thread**: All polling runs on background thread, UI stays responsive

## Comparison: Old vs New

| Aspect | Old (Socket) | New (Long Polling) |
|--------|--------------|-------------------|
| Connection | SignalR WebSocket | HTTP GET |
| Message Format | MessageData wrapper | PrintCommand with content_json |
| Image Handling | Direct image URLs in MessageData | Parse content_json to OrderInvoiceDataDto |
| Template Generation | Not implemented | PrintTemplateGenerator (Bill/Label/Kitchen) |
| Polling | Custom loop | PrintPollingService |
| Status Updates | Not implemented | UpdatePrintStatusAsync() |
| UI Thread | May block | Always background thread |
| Error Handling | Basic | Comprehensive with logging |

## Testing

To test the new system:

1. **Start Application**
   - Polling begins automatically via InitializePrintPolling()

2. **Send Test PrintCommand via API**
   ```
   POST /api/v1/print-commands
   {
     "order_id": 100,
     "print_type": 1,
     "content_json": "{...OrderInvoiceDataDto...}",
     "printer_device_id": 1,
     "status": 1
   }
   ```

3. **Monitor UI**
   - Check RichTextBox for log messages
   - Verify balloon notifications appear
   - Confirm printer output

4. **Verify Status Update**
   - Check API that print status updated to 2 (success) or 3 (failure)

## Support

For issues:
1. Check LogWriter output for error messages
2. Check Debug output in Visual Studio
3. Verify PrinterDevice is returned from GetPrinterForCommandAsync()
4. Verify API endpoints are configured correctly
5. See [IMPLEMENTATION_CHECKLIST.md](../IMPLEMENTATION_CHECKLIST.md) for common issues
