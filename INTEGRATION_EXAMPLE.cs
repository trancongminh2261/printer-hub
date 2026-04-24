// === EXAMPLE: How to use PrintPollingService in MainWindowViewModel ===
// 
// This example shows how to integrate the new long polling approach
// (Replace socket connection with this approach)

// ============ IN MAINWINDOWVIEWMODEL CONSTRUCTOR OR INITIALIZE METHOD ============

private PrintPollingService _printPollingService;
private Dictionary<string, PrinterDevice> _printerDeviceMap; // Cache for printer devices

// Initialize polling service
public void InitializePrintPolling()
{
    try
    {
        _printPollingService = new PrintPollingService(this.Tenant);
        
        // Subscribe to events
        _printPollingService.OnPrintCommandReceived += (sender, args) =>
        {
            HandlePrintCommandReceived(args.Command);
        };

        _printPollingService.OnPrintStatusChanged += (sender, args) =>
        {
            System.Windows.Application.Current?.Dispatcher?.Invoke(() =>
            {
                var statusText = args.Success ? \"✅ In thành công\" : \"❌ In thất bại\";
                LogWriter?.AppendText(\$\"[{DateTime.Now:HH:mm:ss}] Lệnh {args.CommandId}: {statusText} - {args.Message}\n\");
                LogWriter?.ScrollToEnd();
            });
        };

        // Start polling (adjust interval as needed)
        _printPollingService.StartPolling(pollIntervalSeconds: 5);
    }
    catch (Exception ex)
    {
        System.Diagnostics.Debug.WriteLine(\$\"Error initializing polling: {ex.Message}\");
    }
}

// ============ HANDLE INCOMING PRINT COMMAND ============

private async void HandlePrintCommandReceived(PrintCommand command)
{
    if (command == null)
        return;

    try
    {
        // Get printer for this command
        var printer = await GetPrinterForCommandAsync(command);
        if (printer == null)
        {
            System.Diagnostics.Debug.WriteLine(\$\"No printer found for command {command.id}\");
            return;
        }

        // Log to UI
        System.Windows.Application.Current?.Dispatcher?.Invoke(() =>
        {
            var printTypeText = command.print_type switch
            {
                1 => \"Hóa đơn\",
                2 => \"Tem\",
                3 => \"Phiếu bếp\",
                _ => \"Unknown\"
            };

            LogWriter?.AppendText(\$\"[{DateTime.Now:HH:mm:ss}] Nhận lệnh in #{command.id} - Loại: {printTypeText} - Máy in: {printer.printer_name}\n\");
            LogWriter?.ScrollToEnd();

            TrayIcon._notifyIcon?.ShowBalloonTip(3000, \"Lệnh in mới\", \$\"Đang in {printTypeText}...\", ToolTipIcon.Info);
        });

        // Process print command asynchronously
        await _printPollingService.ProcessPrintAsync(command, printer);
    }
    catch (Exception ex)
    {
        System.Diagnostics.Debug.WriteLine(\$\"Error processing command: {ex.Message}\");
    }
}

// ============ GET PRINTER FOR COMMAND ============

private async Task<PrinterDevice> GetPrinterForCommandAsync(PrintCommand command)
{
    try
    {
        // If command specifies printer_device_id, use it
        if (command.printer_device_id.HasValue)
        {
            // Try cache first
            var cacheKey = command.printer_device_id.ToString();
            if (_printerDeviceMap?.ContainsKey(cacheKey) == true)
                return _printerDeviceMap[cacheKey];

            // Otherwise fetch from API (YOUR_API endpoint)
            // var printer = await FetchPrinterFromApiAsync(command.printer_device_id.Value);
            // return printer;
        }

        // Otherwise, use station_id to find default printer
        if (command.station_id.HasValue)
        {
            // Fetch printer by station (YOUR_API endpoint)
            // var printer = await FetchPrinterByStationAsync(command.station_id.Value);
            // return printer;
        }

        return null;
    }
    catch (Exception ex)
    {
        System.Diagnostics.Debug.WriteLine(\$\"Error getting printer: {ex.Message}\");
        return null;
    }
}

// ============ ON APPLICATION CLOSE ============

private void OnApplicationClosing()
{
    // Stop polling when app closes
    _printPollingService?.StopPolling();
}
