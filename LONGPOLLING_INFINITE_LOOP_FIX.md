# Long Polling Infinite Loop Fix

## Problem Description
Long polling was calling the list of print commands successfully, but completely failing to handle the actual printing task, causing an infinite loop where the same command was repeatedly fetched from the API without being processed.

## Root Causes Identified

### 1. **Missing Error Handling in HandlePrintCommandAsync**
- When an exception occurred during printer lookup or print processing, the exception was caught but **not handled**
- The status update call (`UpdatePrintStatusAsync`) was only called in specific null-check branches
- If an exception occurred before reaching those status update calls, **the command status was never updated** to 3 (Failed)
- The API would continue returning the same pending command on subsequent polls

### 2. **No Timeout Protection on API Calls**
- The printer lookup API calls (`FetchPrinterByIdAsync`, etc.) had no timeout
- If an API call hung, the print command handler would hang indefinitely
- No status update would occur, causing the infinite loop

### 3. **Insufficient Event Handler Error Handling**
- In `PrintPollingService`, the event handler invocation had no error handling
- If an exception occurred in the event handler, it could propagate and break the polling loop

## Solution Implemented

### 1. **Enhanced Error Handling in HandlePrintCommandAsync**
```csharp
try
{
    // All processing logic here
}
catch (Exception ex)
{
    errorMessage = $"Exception: {ex.Message}";
    // Log and set error flag
}
finally
{
    // CRITICAL: Always update status if there was an error
    if (errorMessage != null)
    {
        await _printCommandProcessor.UpdatePrintStatusAsync(
            command.id ?? 0, 
            3,  // Status = 3 (Failed)
            errorMessage,
            auth?.secret_key ?? "",
            auth?.branch_id ?? 0,
            auth?.account_id ?? 0
        );
    }
}
```

**Key Improvement:**
- The `finally` block ALWAYS ensures status is updated to 3 (Failed) if any error occurred
- This prevents the command from being re-fetched in an infinite loop

### 2. **Added Timeout Protection (10 seconds) to Printer Lookup**
```csharp
using (var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10)))
{
    // All API calls now use cancellationToken
    // If lookup takes > 10 seconds, it times out and status is set to 3 (Failed)
}
```

**Benefits:**
- Prevents printer lookup from hanging indefinitely
- Returns control to process other commands
- Ensures status update happens on timeout

### 3. **Added CancellationToken to Fetch Methods**
- `FetchPrinterByIdAsync(printerId, cancellationToken)`
- `FetchDefaultPrinterByStationAsync(stationId, cancellationToken)`
- `FetchDefaultPrinterAsync(cancellationToken)`

All HTTP calls now respect the timeout:
```csharp
var response = await httpClient.GetAsync(url, cancellationToken);
```

### 4. **Improved Event Handler Error Handling**
In `PrintPollingService.cs`:
```csharp
try
{
    OnPrintCommandReceived?.Invoke(this, new PrintCommandEventArgs { Command = command });
}
catch (Exception eventEx)
{
    System.Diagnostics.Debug.WriteLine($"Error in handler: {eventEx.Message}");
    // Continue to next command instead of breaking the polling loop
}
```

### 5. **Fixed Auth Property Casting**
Changed from:
```csharp
(auth as Auth)?.secret_key ?? ""
```

To:
```csharp
auth?.secret_key ?? ""
```

Since `auth` is already of type `Auth`, the casting was unnecessary.

## How This Fixes the Infinite Loop

### Before (Infinite Loop Scenario):
1. ✅ Poll 1: GetPrintCommandsAsync() returns command #101
2. ❌ Handle command: Exception in printer lookup
3. ❌ Status NOT updated (exception not handled properly)
4. ✅ Poll 2: GetPrintCommandsAsync() returns same command #101 (still pending)
5. ❌ Handle command: Exception again
6. ❌ Status NOT updated again
7. 🔄 **INFINITE LOOP** - Command #101 is forever pending

### After (Fixed Flow):
1. ✅ Poll 1: GetPrintCommandsAsync() returns command #101
2. ❌ Handle command: Exception in printer lookup (caught)
3. ✅ **Status UPDATED to 3 (Failed)** in finally block
4. ✅ Poll 2: GetPrintCommandsAsync() does NOT return command #101 (already failed)
5. ✅ Move to next pending command or wait for new ones

## Testing the Fix

To verify the infinite loop is fixed:

1. **Check logs** - Look for status update messages:
   ```
   [HH:mm:ss] Cập nhật status = 3 (Failed) cho lệnh #101: ...
   [HH:mm:ss] ✓ API status updated: Command 101 -> Failed (3)
   ```

2. **Monitor API calls** - Use network inspector to verify:
   - Commands are only polled once
   - Status updates are sent for failed commands
   - No repeated polls for the same command ID

3. **Test error scenarios**:
   - Disconnect printer: Command should fail with status = 3
   - Printer not found: Command should fail with status = 3
   - API timeout: Command should fail with status = 3 after 10s

## Files Modified

1. **MainWindowViewModel.cs**
   - Enhanced `HandlePrintCommandAsync()` with proper finally block
   - Added timeout to `GetPrinterForCommandAsync()`
   - Updated `FetchPrinterByIdAsync()`, `FetchDefaultPrinterByStationAsync()`, `FetchDefaultPrinterAsync()` to use CancellationToken
   - Fixed auth property casting

2. **PrintPollingService.cs**
   - Added try-catch for event handler to prevent breaking the polling loop

## Additional Recommendations

1. **Implement exponential backoff** in polling retry:
   - Current: 5 second fixed interval
   - Suggested: 5s → 10s → 30s if repeated failures

2. **Add command retry tracking**:
   - Don't send the same command to failed state immediately
   - Allow N retries before final failure

3. **Monitor infinite loop** in production:
   - Alert if same command_id is processed multiple times in 1 minute
   - Alert if UpdatePrintStatusAsync fails repeatedly

4. **Consider persistent queue**:
   - Store failed commands locally
   - Retry on app restart
   - Prevent data loss

## Summary

The infinite loop was caused by missing error handling that prevented status updates. By ensuring that **EVERY error path** updates the command status to 3 (Failed), we prevent commands from being re-polled infinitely. The fix also adds timeout protection to prevent hanging on API calls.
