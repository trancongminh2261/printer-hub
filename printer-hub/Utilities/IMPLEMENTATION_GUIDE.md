# Print Command Processing System - Implementation Guide

## 📋 Overview

A complete print command processing system with:
- ✅ **Real API Integration** (`https://localhost:44345/api/printcommand`)
- ✅ **Automatic Retry Logic** (up to 2 retries with exponential backoff)
- ✅ **Smart Long Polling** (minimum 2-second delays to protect server)
- ✅ **Error Handling** (status = 3 on final failure)
- ✅ **Server Load Protection** (exponential backoff on errors)

---

## 🚀 Quick Start

### Step 1: Initialize in Your ViewModel

```csharp
// In PrinterListControlViewModel or your main service
private PrintCommandCoordinator _coordinator;

public void InitializePrintCommandProcessing(Auth auth)
{
    var processorConfig = new PrintCommandProcessorConfig
    {
        ApiDomain = "https://localhost:44345",
        MaxRetryAttempts = 2,
        RetryDelayMs = 1000,
        RetryBackoffMultiplier = 2.0
    };

    var pollingConfig = new PollingServiceConfig
    {
        PollingTimeoutSeconds = 30,
        MinPollingDelayMs = 2000,  // IMPORTANT: Avoid server overload
        MaxPollingDelayMs = 30000,
        BackoffMultiplier = 1.5
    };

    _coordinator = new PrintCommandCoordinator(
        auth.branch_id,
        auth.account_id,
        auth.secret_key,
        stationId => GetPrinterByStation(stationId),
        processorConfig,
        pollingConfig);

    // Optional: Subscribe to events
    _coordinator.OnProcessingStarted += (s, cmd) => Console.WriteLine($"Printing {cmd.id}...");
    _coordinator.OnProcessingCompleted += (s, result) => 
        Console.WriteLine($"Print {result.Command.id}: {(result.Success ? "OK" : "FAILED")}");

    // Start background processing
    _coordinator.Start();
}

public void ShutdownPrintCommandProcessing()
{
    _coordinator?.Stop();
}

private PrinterDevice GetPrinterByStation(int stationId)
{
    // Get printer from your list based on station
    return _printerList.FirstOrDefault(p => p.station_id == stationId);
}
```

### Step 2: Call from Main Window Initialization

```csharp
public MainWindow()
{
    InitializeComponent();
    
    // Load auth
    var auth = LoadAuthenticationData();
    
    // Initialize print command processing
    var viewModel = new PrinterListControlViewModel();
    viewModel.InitializePrintCommandProcessing(auth);
    
    this.DataContext = viewModel;
}
```

### Step 3: Handle Shutdown Properly

```csharp
protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
{
    var viewModel = this.DataContext as PrinterListControlViewModel;
    viewModel?.ShutdownPrintCommandProcessing();
    
    base.OnClosing(e);
}
```

---

## 📊 API Endpoints

### Get Print Commands (Long Polling)

```
GET https://localhost:44345/api/printcommand?branch_id=1&account_id=1

Headers:
  accept: text/plain
  printerid: {secret_key}

Response:
{
  "statusCode": 0,
  "message": "Success",
  "data": [
    {
      "id": 1,
      "branch_id": 1,
      "account_id": 1,
      "print_type": 1,           // 1=Bill, 2=Label, 3=KitchenReceipt
      "station_id": 1,
      "content_json": "{...}",
      "status": 1,               // 1=Pending
      "error_message": null,
      "printer_device_id": 1
    }
  ]
}
```

### Update Print Command Status (PUT)

```
PUT https://localhost:44345/api/printcommand

Headers:
  accept: text/plain
  printerid: {secret_key}

Body:
{
  "id": 1,
  "branch_id": 1,
  "account_id": 1,
  "status": 2,               // 2=Completed, 3=Failed
  "error_message": null,
  "updated": 1713984000      // Unix timestamp
}

Response: 200 OK
```

---

## 🔄 Processing Workflow

### Successful Print

```
┌─ Get pending commands
│  └─ API returns command with status=1
├─ Select printer for station
├─ Parse content_json (invoice data)
├─ Generate print template
├─ Send to printer
│  └─ SUCCESS
└─ Update status: status=2 (Completed)
   └─ PUT to API
```

### Failed Print (with Retry)

```
┌─ Get pending commands
├─ Attempt 1: Send to printer
│  └─ FAIL (printer error)
├─ Wait 1000ms (retry delay)
├─ Attempt 2: Send to printer
│  └─ FAIL
├─ Wait 2000ms (1000 * 2.0 multiplier)
├─ Attempt 3: Send to printer
│  └─ FAIL
└─ Update status: status=3 (Failed)
   ├─ error_message: "Print failed after 2 retry attempts"
   └─ PUT to API
```

### Polling with Server Load Protection

```
[T0]    Poll API (timeout: 30s)
[T30]   No commands → wait 2s (minimum delay)
[T32]   Poll API
...
[T...]  API ERROR → wait 2s
[T...+2]  Poll API
[T...+4]  API ERROR → wait 3s (2 * 1.5 backoff)
[T...+7]  Poll API
...
[After 5 errors] → wait 30s (maximum)
[T...+30] Poll API
[T...+40] API SUCCESS → reset to 2s delay
```

---

## ⚙️ Configuration

### PrintCommandProcessorConfig

| Parameter | Default | Description |
|-----------|---------|-------------|
| `ApiDomain` | `https://localhost:44345` | Real API server URL |
| `MaxRetryAttempts` | `2` | Max retry attempts (1-2 recommended) |
| `RetryDelayMs` | `1000` | Initial delay between retries (ms) |
| `RetryBackoffMultiplier` | `2.0` | Exponential backoff multiplier |

**Retry Example with Defaults:**
- Attempt 1: immediate
- Attempt 2: after 1000ms
- Attempt 3: after 2000ms (1000 * 2)
- If all fail → status = 3

### PollingServiceConfig

| Parameter | Default | Description |
|-----------|---------|-------------|
| `PollingTimeoutSeconds` | `30` | Server timeout (long polling) |
| `MinPollingDelayMs` | `2000` | **Minimum delay (CRITICAL!)** |
| `MaxPollingDelayMs` | `30000` | Maximum delay on errors |
| `BackoffMultiplier` | `1.5` | Exponential backoff multiplier |
| `ErrorThresholdForReset` | `5` | Errors before max delay |

**⚠️ Important:** `MinPollingDelayMs` should be **at least 2-5 seconds** to avoid server overload.

---

## 🎯 Status Codes

| Code | Meaning | When | Action |
|------|---------|------|--------|
| `1` | Pending | Initial state | Client should poll and process |
| `2` | Completed | Print succeeded | Client sent update via PUT |
| `3` | Failed | Print failed after retries | Client sent update via PUT + error_message |

---

## 🛡️ Error Handling

### Automatic Error Updates

The system automatically updates status to `3` (Failed) when:

1. **Invalid Input**
   - Command or printer is null
   - content_json cannot be parsed

2. **Template Generation Failed**
   - Print type unknown
   - Invoice data invalid
   - Cannot generate template

3. **Printer Error**
   - Printer not found
   - Printer connection failed
   - Print command rejected
   - After all retry attempts exhausted

4. **API Update Failed**
   - Network error
   - Server error
   - Invalid response format

**All errors include:** `error_message` with description

---

## 📈 Server Load Protection

### Why It's Important

Without protection, the system would:
- Poll API every millisecond
- Retry immediately on failure
- Overwhelm server with requests
- Cause cascading failures

### Protection Mechanisms

1. **Minimum Polling Delay (2 seconds)**
   - Enforced between every poll
   - Even on timeout, wait 2 seconds

2. **Exponential Backoff on Error**
   - Error 1: 2s
   - Error 2: 3s (2 * 1.5)
   - Error 3: 4.5s
   - Error 4: 6.75s
   - Error 5+: 30s (max)

3. **Sequential Processing**
   - One print at a time
   - No parallel printing
   - Printer not overwhelmed

4. **Long Polling**
   - Server holds connection
   - Only responds when data available
   - Efficient compared to frequent polling

---

## 📝 Logging & Monitoring

### Debug Output

All messages go to `System.Diagnostics.Debug`:

```
[PrintCommandProcessor] ✓ Print command 1 completed successfully
[PrintCommandPollingService] ✓ Received 2 print command(s)
[PrintCommandCoordinator] 📥 Processing 2 command(s)...
[PrintCommandProcessor] ✓ Print command 2 completed successfully
```

### Get Status

```csharp
var (isRunning, currentDelayMs, errorCount) = _coordinator.GetStatus();

Console.WriteLine($"Running: {isRunning}");
Console.WriteLine($"Current polling delay: {currentDelayMs}ms");
Console.WriteLine($"Error count: {errorCount}");
```

---

## 🧪 Testing

### Test Retry Logic

1. Disconnect printer
2. Send print command
3. Watch system retry 2 times
4. Verify status = 3 with error_message

### Test Long Polling

1. Shut down API server
2. Watch system backoff exponentially
3. Start API server again
4. Verify system resumes normal polling

### Test Load

1. Send 100 print commands rapidly
2. Monitor CPU/Network usage
3. Verify polling delay stays >= 2 seconds
4. Verify commands process sequentially

---

## ❌ Common Issues & Solutions

### Issue: "Too many API calls"

**Solution:** Increase `MinPollingDelayMs` to 5000-10000ms

```csharp
pollingConfig.MinPollingDelayMs = 5000; // 5 seconds
```

### Issue: "Print commands stuck pending"

**Solution:** Check printer selector function returns valid printer

```csharp
private PrinterDevice GetPrinterByStation(int stationId)
{
    var printer = _printerList.FirstOrDefault(p => p.station_id == stationId);
    if (printer == null)
        System.Diagnostics.Debug.WriteLine($"ERROR: No printer for station {stationId}");
    return printer;
}
```

### Issue: "Rapid retry doesn't help"

**Solution:** Actual printer issue, not retry issue. Check:
- Printer is powered on
- Printer is connected (USB/LAN/Bluetooth)
- Printer has paper
- Printer not in error state

### Issue: "Server crashes under load"

**Solution:** Already protected by:
- Minimum 2-second polling delay
- Exponential backoff on errors
- Sequential processing (no parallel)

If still having issues:
- Increase `MinPollingDelayMs` to 5000+
- Reduce `MaxRetryAttempts` to 1
- Check server logs for bottleneck

---

## 📦 Files & Classes

| File | Purpose |
|------|---------|
| `PrintCommandProcessor.cs` | Core processor with retry logic + API calls |
| `PrintCommandPollingService.cs` | Long polling with server load protection |
| `PrintCommandCoordinator.cs` | Coordinator managing workflow |
| `PRINT_COMMAND_CONFIG.md` | Configuration guide (this file) |
| `INTEGRATION_EXAMPLE_USAGE.cs` | Code examples |

---

## ✅ Implementation Checklist

- [ ] Replace API domain with real server
- [ ] Update authentication (secret_key)
- [ ] Implement printer selector function
- [ ] Initialize coordinator in ViewModel
- [ ] Subscribe to events (optional)
- [ ] Add shutdown handling
- [ ] Test with real printer
- [ ] Test error scenarios
- [ ] Monitor first week of production
- [ ] Adjust retry/polling delays as needed

---

## 🎓 Key Takeaways

1. **Retry automatically:** Up to 2 retries with exponential backoff
2. **Polling protected:** Minimum 2-second delay between polls
3. **Error tracked:** Failed prints update status = 3 with error_message
4. **Server safe:** Exponential backoff prevents hammering
5. **Simple usage:** One-line start: `_coordinator.Start()`

---

**Last Updated:** 2024
**System:** Printer Hub - Print Command Processor v1.0
