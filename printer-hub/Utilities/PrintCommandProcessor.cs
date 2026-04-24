using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using MonaPrinterHub.Models;
using printer.Models;
using printer;

namespace printer.Utilities
{
    /// <summary>
    /// Configuration cho PrintCommandProcessor
    /// </summary>
    public class PrintCommandProcessorConfig
    {
        /// <summary>
        /// API domain (mặc định: từ CoreContant.DOMAIN_FNB)
        /// </summary>
        public string ApiDomain { get; set; } = CoreContant.DOMAIN_FNB;

        /// <summary>
        /// Số lần retry tối đa khi in lỗi (mặc định: 2)
        /// </summary>
        public int MaxRetryAttempts { get; set; } = 2;

        /// <summary>
        /// Delay giữa các lần retry (milliseconds, mặc định: 1000ms)
        /// </summary>
        public int RetryDelayMs { get; set; } = 1000;

        /// <summary>
        /// Multiplier cho exponential backoff (mặc định: 2)
        /// </summary>
        public double RetryBackoffMultiplier { get; set; } = 2.0;
    }

    /// <summary>
    /// Service xử lý in từ PrintCommand (long polling)
    /// Xử lý retry, error handling, và update status
    /// </summary>
    public class PrintCommandProcessor
    {
        private readonly HttpClient _httpClient;
        private readonly PrintCommandProcessorConfig _config;

        public PrintCommandProcessor(HttpClient httpClient = null, PrintCommandProcessorConfig config = null)
        {
            _httpClient = httpClient ?? new HttpClient();
            _config = config ?? new PrintCommandProcessorConfig();
            
            // Ignore SSL errors for localhost (dev purposes only!)
            if (_config.ApiDomain.Contains("localhost") || _config.ApiDomain.Contains("127.0.0.1"))
            {
                ServicePointManager.ServerCertificateValidationCallback += (sender, cert, chain, sslPolicyErrors) => true;
            }
        }

        /// <summary>
        /// Process print command - in phiếu với retry logic
        /// Tự động retry 1-2 lần nếu thất bại, sau đó update status = 3
        /// </summary>
        public async Task<bool> ProcessPrintCommandAsync(
            PrintCommand command, 
            string secretKey,
            int branchId,
            int accountId)
        {
            if (command == null)
            {
                await UpdatePrintStatusAsync(command?.id ?? 0, 3, "Invalid input data", secretKey, branchId, accountId);
                return false;
            }

            int retryCount = 0;
            int delayMs = _config.RetryDelayMs;

            while (retryCount <= _config.MaxRetryAttempts)
            {
                try
                {
                    bool printSuccess = await ExecutePrintCommandAsync(command);

                    if (printSuccess)
                    {
                        // In thành công - update status = 2
                        await UpdatePrintStatusAsync(command.id ?? 0, 2, null, secretKey, branchId, accountId);
                        LogMessage($"✓ Print command {command.id} completed successfully");
                        return true;
                    }

                    // In thất bại - retry
                    retryCount++;
                    if (retryCount <= _config.MaxRetryAttempts)
                    {
                        LogMessage($"⚠ Print command {command.id} failed. Retrying ({retryCount}/{_config.MaxRetryAttempts}) in {delayMs}ms...");
                        await Task.Delay(delayMs);
                        delayMs = (int)(delayMs * _config.RetryBackoffMultiplier); // Exponential backoff
                    }
                }
                catch (Exception ex)
                {
                    LogMessage($"✗ Exception processing command {command.id}: {ex.Message}");
                    retryCount++;
                    
                    if (retryCount <= _config.MaxRetryAttempts)
                    {
                        LogMessage($"⚠ Retrying ({retryCount}/{_config.MaxRetryAttempts}) in {delayMs}ms...");
                        await Task.Delay(delayMs);
                        delayMs = (int)(delayMs * _config.RetryBackoffMultiplier);
                    }
                }
            }

            // Tất cả retry đều thất bại - update status = 3 (Failed)
            string finalError = "Print failed after " + _config.MaxRetryAttempts + " retry attempts";
            await UpdatePrintStatusAsync(command.id ?? 0, 3, finalError, secretKey, branchId, accountId);
            LogMessage($"✗ Print command {command.id} failed - status updated to 3 (Failed)");
            return false;
        }

        /// <summary>
        /// Execute actual print (internal method)
        /// </summary>
        private async Task<bool> ExecutePrintCommandAsync(PrintCommand command)
        {
            // Parse content_json to OrderInvoiceDataDto
            var invoiceData = JsonSerializer.Deserialize<OrderInvoiceDataDto>(command.content_json);
            if (invoiceData == null)
                throw new Exception("Invalid invoice data format");

            var printer = JsonSerializer.Deserialize<PrinterDevice>(command.printer_device_json);
            if (printer == null)
                throw new Exception("Invalid printer data format");

            // Generate template based on print type
            List<string> templateLines = null;

            switch (command.print_type)
            {
                case 1: // Bill/Invoice
                    templateLines = PrintTemplateGenerator.GenerateBillTemplate(invoiceData);
                    break;

                case 2: // Label
                    if (command.order_detail_id.HasValue && invoiceData.order_details?.Count > 0)
                    {
                        var detail = invoiceData.order_details.FirstOrDefault(d => d.id == command.order_detail_id);
                        if (detail != null)
                            templateLines = PrintTemplateGenerator.GenerateLabelTemplate(invoiceData, detail);
                    }
                    break;

                case 3: // Kitchen Receipt
                    templateLines = PrintTemplateGenerator.GenerateKitchenReceiptTemplate(invoiceData);
                    break;

                default:
                    throw new Exception($"Unknown print type: {command.print_type}");
            }

            if (templateLines == null || templateLines.Count == 0)
                throw new Exception("Failed to generate print template");

            // Convert template lines to printer commands
            var zplDatas = new List<string>(); // ZPL commands if needed

            // Send to printer based on connection type
            bool printSuccess = false;

            switch (printer.type_connect)
            {
                case 1: // USB
                    printSuccess = PrinterHelper.SendToPrinterUSB(printer, templateLines, zplDatas, false);
                    break;

                case 2: // LAN
                    printSuccess = PrinterHelper.SendToPrinterLAN(printer, templateLines, zplDatas, false);
                    break;

                case 3: // Bluetooth
                    printSuccess = PrinterHelper.SendToPrinterBluetooth(printer, templateLines, zplDatas, false);
                    break;

                default:
                    throw new Exception($"Unsupported printer connection type: {printer.type_connect}");
            }

            if (!printSuccess)
                throw new Exception("Printer returned error");

            return true;
        }

        /// <summary>
        /// Update print command status on API (PUT request)
        /// Sử dụng PUT API: /api/printcommand
        /// Có retry logic với exponential backoff
        /// </summary>
        public async Task<bool> UpdatePrintStatusAsync(
            int commandId, 
            int status, 
            string errorMessage, 
            string secretKey,
            int branchId,
            int accountId)
        {
            try
            {
                if (commandId <= 0)
                    return false;

                // PUT to /api/printcommand with command ID in body
                var url = $"{_config.ApiDomain}/api/printcommand";

                var updateData = new
                {
                    id = commandId,
                    branch_id = branchId,
                    account_id = accountId,
                    status = status, // 1=Pending, 2=Completed, 3=Failed
                    error_message = errorMessage ?? "",
                    updated = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
                };

                var jsonContent = JsonSerializer.Serialize(updateData);
                var statusText = GetStatusText(status);

                // Retry logic với exponential backoff
                int retryCount = 0;
                int delayMs = 500;
                int maxRetries = 3;

                while (retryCount <= maxRetries)
                {
                    try
                    {
                        var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");
                        _httpClient.DefaultRequestHeaders.Clear();
                        _httpClient.DefaultRequestHeaders.Add("accept", "text/plain");
                        _httpClient.DefaultRequestHeaders.Add("printerid", secretKey.Trim());

                        var response = await _httpClient.PutAsync(url, content);

                        if (response.IsSuccessStatusCode)
                        {
                            LogMessage($"✓ API status updated: Command {commandId} -> {statusText}");
                            return true;
                        }

                        string errorContent = await response.Content.ReadAsStringAsync();
                        LogMessage($"⚠ API update failed: {response.StatusCode} - {errorContent}");

                        // Retry nếu còn lần retry
                        if (retryCount < maxRetries)
                        {
                            retryCount++;
                            LogMessage($"⚠ Retrying API status update ({retryCount}/{maxRetries}) in {delayMs}ms...");
                            await Task.Delay(delayMs);
                            delayMs = (int)(delayMs * 2); // Exponential backoff
                        }
                        else
                        {
                            LogMessage($"✗ API status update failed after {maxRetries} retries");
                            return false;
                        }
                    }
                    catch (Exception innerEx)
                    {
                        LogMessage($"✗ Exception during API update: {innerEx.Message}");
                        retryCount++;
                        
                        if (retryCount < maxRetries)
                        {
                            LogMessage($"⚠ Retrying API status update ({retryCount}/{maxRetries}) in {delayMs}ms...");
                            await Task.Delay(delayMs);
                            delayMs = (int)(delayMs * 2);
                        }
                        else
                        {
                            return false;
                        }
                    }
                }

                return false;
            }
            catch (Exception ex)
            {
                LogMessage($"✗ Error updating print status: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Get human-readable status text
        /// </summary>
        private string GetStatusText(int status)
        {
            switch (status)
            {
                case 1: return "Pending (1)";
                case 2: return "Completed (2)";
                case 3: return "Failed (3)";
                default: return $"Unknown ({status})";
            }
        }

        /// <summary>
        /// Get print commands from API (long polling)
        /// GET /api/printcommand?branch_id={branchId}&account_id={accountId}
        /// Long polling sẽ timeout sau timeoutSeconds (bình thường), sau đó reconnect ngay
        /// </summary>
        public async Task<List<PrintCommand>> GetPrintCommandsAsync(
            int branchId, 
            int accountId,
            string secretKey, 
            int timeoutSeconds = 30)
        {
            try
            {
                var url = $"{_config.ApiDomain}/api/printcommand?branch_id={branchId}&account_id={accountId}";

                _httpClient.DefaultRequestHeaders.Clear();
                _httpClient.DefaultRequestHeaders.Add("accept", "text/plain");
                _httpClient.DefaultRequestHeaders.Add("printerid", secretKey.Trim());

                // Set longer timeout để cho phép long polling chờ trên server
                // CancellationToken dùng để handle unexpected cancellations (không phải timeout)
                using (var cts = new CancellationTokenSource(TimeSpan.FromSeconds(timeoutSeconds + 10)))
                {
                    try
                    {
                        var response = await _httpClient.GetAsync(url, HttpCompletionOption.ResponseContentRead, cts.Token);

                        if (!response.IsSuccessStatusCode)
                        {
                            LogMessage($"⚠ API error getting commands: {response.StatusCode}");
                            
                            // Log error details nếu có
                            try
                            {
                                var errorContent = await response.Content.ReadAsStringAsync();
                                if (!string.IsNullOrEmpty(errorContent))
                                    LogMessage($"  Error details: {errorContent.Substring(0, Math.Min(100, errorContent.Length))}");
                            }
                            catch { }
                            
                            return new List<PrintCommand>();
                        }

                        var content = await response.Content.ReadAsStringAsync();
                        
                        if (string.IsNullOrEmpty(content))
                        {
                            LogMessage("ℹ No pending print commands (long polling timeout - normal)");
                            return new List<PrintCommand>();
                        }

                        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                        var result = JsonSerializer.Deserialize<ApiResponse<List<PrintCommand>>>(content, options);

                        var commands = result?.data ?? new List<PrintCommand>();
                        if (commands.Count > 0)
                        {
                            LogMessage($"✓ Got {commands.Count} pending print command(s)");
                        }

                        return commands;
                    }
                    catch (OperationCanceledException ex)
                    {
                        // Timeout từ CancellationToken (bình thường cho long polling)
                        LogMessage($"ℹ Long polling timeout after {timeoutSeconds}s - reconnecting");
                        return new List<PrintCommand>();
                    }
                }
            }
            catch (TaskCanceledException ex)
            {
                // TaskCanceledException (parent class của OperationCanceledException)
                LogMessage($"ℹ Long polling request timeout (normal behavior) - will reconnect");
                return new List<PrintCommand>();
            }
            catch (HttpRequestException ex)
            {
                LogMessage($"✗ Network error getting commands: {ex.Message}");
                return new List<PrintCommand>();
            }
            catch (Exception ex)
            {
                LogMessage($"✗ Error getting print commands: {ex.GetType().Name} - {ex.Message}");
                return new List<PrintCommand>();
            }
        }

        /// <summary>
        /// Helper method for logging
        /// </summary>
        private void LogMessage(string message)
        {
            System.Diagnostics.Debug.WriteLine($"[PrintCommandProcessor] {message}");
        }

        /// <summary>
        /// API response wrapper - matches server response format
        /// </summary>
        private class ApiResponse<T>
        {
            public T data { get; set; }
            public string message { get; set; }
            public int statusCode { get; set; }
        }
    }
}
