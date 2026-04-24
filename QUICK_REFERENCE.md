# Quick Reference - MainWindowViewModel Long Polling

## Start Polling (On App Startup)
```csharp
var vm = new MainWindowViewModel();
vm.Tenant = new Auth { BranchId = "1", SecretKey = "token" };
vm.InitializePrintPolling();  // ✅ Starts background polling
```

## Stop Polling (On App Close)
```csharp
vm.StopPrintPolling();  // ✅ Stops gracefully
```

## Event Subscriptions (Already Handled Internally)
```csharp
// OnPrintCommandReceived - Automatic
// → Logs command, shows notification, processes print

// OnPrintStatusChanged - Automatic  
// → Logs result (success/failure) to UI
```

## Logging
```csharp
// Automatic via LogToUI() method
LogWriter.AppendText("message\n");  // UI shows with timestamp + icon
```

## Print Processing Flow
```
API (Long Polling) → PrintCommand received
  ↓
Parse content_json → OrderInvoiceDataDto
  ↓
Get PrinterDevice (TODO: implement)
  ↓
Lock semaphore (sequential per printer)
  ↓
PrintCommandProcessor.ProcessPrintCommandAsync()
  ├─ Generate template
  ├─ Convert to image/ESC-POS (TODO)
  ├─ Send to printer
  └─ Update API status
  ↓
Release semaphore
  ↓
Log result to UI
```

## What You Need to Implement

### 1. GetPrinterForCommandAsync() - REQUIRED
```csharp
// In MainWindowViewModel.cs
private async Task<PrinterDevice> GetPrinterForCommandAsync(PrintCommand command)
{
    // TODO: Implement printer lookup logic
    // Use command.printer_device_id or command.station_id
    // Return PrinterDevice or null
}
```

### 2. PrinterDevice Lookup - YOUR CODE
```csharp
// Example: From memory
var printer = _localPrinterCache.GetOrDefault(command.printer_device_id);

// Example: From API
var printer = await _apiService.GetPrinterAsync(command.printer_device_id);

// Example: Default
var printer = GetDefaultPrinterForBranch(command.station_id);
```

### 3. Image/ESC-POS Conversion - IN PrintCommandProcessor (TODO)
```csharp
// In PrintCommandProcessor.cs around line 70
// Current: List<string> templateLines = ...
// TODO: Convert to image or ESC-POS commands
```

## Configuration

### API Endpoints (in PrintCommandProcessor.cs)
```csharp
_apiDomain = "https://your-real-api.com";
// Expected endpoints:
// GET  /api/v1/print-commands?branch_id={id}&status=1&timeout=30
// PATCH /api/v1/print-commands/{id}/status
```

### Tenant Info (in MainWindowViewModel)
```csharp
Tenant.BranchId  = "1";           // Your branch ID
Tenant.SecretKey = "your-token";  // API authorization
```

## Print Types
```
1 = Hóa đơn (Bill)
2 = Tem (Label)  
3 = Phiếu bếp (Kitchen Receipt)
```

## Printer Connection Types
```
1 = USB
2 = LAN
3 = Bluetooth
```

## Status Codes
```
1 = Pending (đang chờ)
2 = Completed (đã in thành công)
3 = Failed (in thất bại)
```

## UI Logging
```
❌ Error message        (Red X)
ℹ️ Info message        (Blue circle)
✓  Success message     (Checkmark)
✅ Completed message   (Green check)
```

## Common Issues

**Problem:** GetPrinterForCommandAsync() returns null
**Solution:** Implement printer lookup logic

**Problem:** Printing doesn't start
**Solution:** Make sure InitializePrintPolling() was called

**Problem:** No logs appearing
**Solution:** Check LogWriter is set on ViewModel

**Problem:** API returning 404
**Solution:** Verify real API endpoints configured in PrintCommandProcessor

## Next Steps

1. ✅ MainWindowViewModel updated
2. ⏳ Implement GetPrinterForCommandAsync()
3. ⏳ Replace fake API endpoints with real ones
4. ⏳ Implement image/ESC-POS conversion
5. ⏳ Test with real API and printers

## Files to Review
- MainWindowViewModel.cs - Updated (this file)
- PrintPollingService.cs - Background polling
- PrintCommandProcessor.cs - Print processing + API
- PrintTemplateGenerator.cs - Template generation
- OrderInvoiceDataDto.cs - Data structure

## Support

See comprehensive docs:
- MAINWINDOWVIEWMODEL_UPDATE.md
- ARCHITECTURE_DIAGRAM.md
- PRINT_SYSTEM_README.md
- INTEGRATION_EXAMPLE.cs
