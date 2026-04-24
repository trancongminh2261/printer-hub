using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using MonaPrinterHub.Models;
using printer.Models;
using printer.Utilities;

namespace printer.Examples
{
    /// <summary>
    /// Integration example: How to use PrintCommandCoordinator
    /// ============================================================
    /// 
    /// This shows how to integrate the print command processing system
    /// into your ViewModel or service.
    /// 
    /// Key Components:
    /// 1. PrintCommandProcessor: xử lý print + retry + update status
    /// 2. PrintCommandPollingService: long polling + backoff
    /// 3. PrintCommandCoordinator: quản lý toàn bộ workflow
    /// </summary>
    public class PrintCommandIntegrationExample
    {
        private PrintCommandCoordinator _coordinator;
        private int _branchId = 1;
        private int _accountId = 1;
        private string _secretKey = "your-secret-key-here";

        /// <summary>
        /// Example 1: Basic Setup
        /// Khởi tạo coordinator với default config
        /// </summary>
        public void Example1_BasicSetup()
        {
            // Cấu hình processor (retry logic)
            var processorConfig = new PrintCommandProcessorConfig
            {
                ApiDomain = "https://localhost:44345", // Real API endpoint
                MaxRetryAttempts = 2,
                RetryDelayMs = 1000,
                RetryBackoffMultiplier = 2.0
            };

            // Cấu hình polling (long polling)
            var pollingConfig = new PollingServiceConfig
            {
                PollingTimeoutSeconds = 30,
                MinPollingDelayMs = 2000, // Tối thiểu 2 giây giữa các poll
                MaxPollingDelayMs = 30000, // Tối đa 30 giây
                BackoffMultiplier = 1.5
            };

            // Tạo coordinator
            _coordinator = new PrintCommandCoordinator(
                _branchId,
                _accountId,
                _secretKey,
                SelectPrinterForStation, // Function để chọn máy in
                processorConfig,
                pollingConfig);

            // Subscribe to events
            _coordinator.OnProcessingStarted += (s, cmd) =>
                Console.WriteLine($"[START] Processing command {cmd.id} ({cmd.print_type})");

            _coordinator.OnProcessingCompleted += (s, result) =>
                Console.WriteLine($"[DONE] Command {result.Command.id} - Success: {result.Success}");

            _coordinator.OnProcessingError += (s, error) =>
                Console.WriteLine($"[ERROR] Command {error.Command?.id} - {error.Error.Message}");

            // Start processing
            _coordinator.Start();
        }

        /// <summary>
        /// Example 2: Aggressive Retry (for critical prints)
        /// </summary>
        public void Example2_AggressiveRetry()
        {
            var processorConfig = new PrintCommandProcessorConfig
            {
                ApiDomain = "https://localhost:44345",
                MaxRetryAttempts = 3, // Retry 3 lần
                RetryDelayMs = 500, // Retry nhanh hơn
                RetryBackoffMultiplier = 1.5 // Backoff nhẹ hơn
            };

            _coordinator = new PrintCommandCoordinator(
                _branchId,
                _accountId,
                _secretKey,
                SelectPrinterForStation,
                processorConfig);

            _coordinator.Start();
        }

        /// <summary>
        /// Example 3: Conservative Polling (for high-load systems)
        /// Ít call API hơn, delay dài hơn
        /// </summary>
        public void Example3_ConservativePolling()
        {
            var pollingConfig = new PollingServiceConfig
            {
                PollingTimeoutSeconds = 60, // Timeout dài hơn
                MinPollingDelayMs = 5000, // Delay tối thiểu 5 giây
                MaxPollingDelayMs = 60000, // Max 60 giây
                BackoffMultiplier = 2.0 // Backoff mạnh hơn
            };

            _coordinator = new PrintCommandCoordinator(
                _branchId,
                _accountId,
                _secretKey,
                SelectPrinterForStation,
                config: pollingConfig);

            _coordinator.Start();
        }

        /// <summary>
        /// Example 4: Graceful Shutdown
        /// </summary>
        public void Example4_Shutdown()
        {
            if (_coordinator != null && _coordinator.IsRunning)
            {
                Console.WriteLine("Stopping print command coordinator...");
                _coordinator.Stop();
                Console.WriteLine("Coordinator stopped");
            }
        }

        /// <summary>
        /// Example 5: Monitor Status
        /// </summary>
        public void Example5_MonitorStatus()
        {
            if (_coordinator != null)
            {
                var (isRunning, currentDelayMs, errorCount) = _coordinator.GetStatus();

                Console.WriteLine($"Status:");
                Console.WriteLine($"  Running: {isRunning}");
                Console.WriteLine($"  Current Polling Delay: {currentDelayMs}ms");
                Console.WriteLine($"  Error Count: {errorCount}");
            }
        }

        /// <summary>
        /// Function để chọn máy in cho mỗi lệnh
        /// Được gọi bởi coordinator trước khi process print command
        /// </summary>
        private PrinterDevice SelectPrinterForStation(int stationId)
        {
            // TODO: Implement logic để chọn máy in phù hợp với station
            // Ví dụ: từ database hoặc in-memory list
            
            // For demo:
            var printers = new List<PrinterDevice>
            {
                new PrinterDevice { id = 1, station_id = 1, name = "Printer Station 1", type_connect = 2 },
                new PrinterDevice { id = 2, station_id = 2, name = "Printer Station 2", type_connect = 2 },
            };

            return printers.FirstOrDefault(p => p.station_id == stationId);
        }

        /// <summary>
        /// Example 6: Complete Flow trong ViewModel
        /// </summary>
        public class PrinterListViewModelWithPrintCommand
        {
            private PrintCommandCoordinator _coordinator;

            public void Initialize(Auth auth)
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
                    MinPollingDelayMs = 2000,
                    MaxPollingDelayMs = 30000,
                    BackoffMultiplier = 1.5
                };

                _coordinator = new PrintCommandCoordinator(
                    auth.branch_id,
                    auth.account_id, // or user's account_id
                    auth.secret_key,
                    stationId => GetPrinterByStation(stationId),
                    processorConfig,
                    pollingConfig);

                // Subscribe events
                _coordinator.OnProcessingStarted += OnPrintStarted;
                _coordinator.OnProcessingCompleted += OnPrintCompleted;
                _coordinator.OnProcessingError += OnPrintError;

                // Start background processing
                _coordinator.Start();
            }

            public void Shutdown()
            {
                _coordinator?.Stop();
            }

            private PrinterDevice GetPrinterByStation(int stationId)
            {
                // Get from your printer list
                // return _printerList.FirstOrDefault(p => p.station_id == stationId);
                return null; // TODO: implement
            }

            private void OnPrintStarted(object sender, PrintCommand command)
            {
                // Update UI: show "printing..." status
                System.Diagnostics.Debug.WriteLine($"Printing: {command.id}");
            }

            private void OnPrintCompleted(object sender, (PrintCommand Command, bool Success) result)
            {
                // Update UI: show result
                if (result.Success)
                {
                    System.Diagnostics.Debug.WriteLine($"✓ Print completed: {result.Command.id}");
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"✗ Print failed: {result.Command.id}");
                }
            }

            private void OnPrintError(object sender, (PrintCommand Command, Exception Error) error)
            {
                // Show error to user
                System.Diagnostics.Debug.WriteLine($"Error printing: {error.Error.Message}");
            }
        }

        /// <summary>
        /// Example 7: API Response Handling
        /// 
        /// Server Response Format:
        /// {
        ///   "statusCode": 0,
        ///   "message": "Success",
        ///   "data": [
        ///     {
        ///       "id": 1,
        ///       "created_by": 1,
        ///       "created": 1713984000,
        ///       "branch_id": 1,
        ///       "account_id": 1,
        ///       "order_id": 100,
        ///       "print_type": 1,
        ///       "station_id": 1,
        ///       "content_json": "...",
        ///       "status": 1,
        ///       "error_message": null,
        ///       "printer_device_id": 1
        ///     }
        ///   ]
        /// }
        /// 
        /// Status Codes:
        /// 1 = Pending (chờ in)
        /// 2 = Completed (đã in)
        /// 3 = Failed (lỗi khi in)
        /// 
        /// Workflow:
        /// 1. Client polls API: GET /api/printcommand?branch_id=1&account_id=1
        /// 2. API returns pending commands (status = 1)
        /// 3. Client processes each command (retry up to 2 times)
        /// 4. If successful: PUT with status = 2
        /// 5. If failed: PUT with status = 3 + error_message
        /// 6. Client polls again (minimum 2 second delay)
        /// </summary>
        public void Example7_ApiResponseHandling()
        {
            // Automatic handling by PrintCommandProcessor
            // No need to implement manually
        }

        /// <summary>
        /// Example 8: Retry Behavior
        /// 
        /// Scenario: Print command fails
        /// 
        /// Timeline:
        /// [T0] Get print command from API
        /// [T1] Attempt 1: Send to printer → FAIL
        /// [T2] Wait 1000ms (MinRetryDelayMs)
        /// [T3] Attempt 2: Send to printer → FAIL
        /// [T4] Wait 2000ms (1000 * 2.0 multiplier)
        /// [T5] Attempt 3: Send to printer → FAIL
        /// [T6] Update API: status = 3, error_message = "Print failed after 2 retry attempts"
        /// [T7] Done
        /// 
        /// Total time: ~3000-4000ms
        /// API calls: 2 (get command + update status)
        /// Retry attempts: 3 (initial + 2 retries)
        /// </summary>
        public void Example8_RetryBehavior()
        {
            // Automatic
        }

        /// <summary>
        /// Example 9: Long Polling with Server Load Protection
        /// 
        /// Normal Operation:
        /// [T0] Poll: GET /api/printcommand (timeout: 30s)
        /// [T2] No command → wait 2000ms (MinPollingDelayMs)
        /// [T4] Poll again
        /// ... repeat
        /// 
        /// API Errors:
        /// [T0] Poll → ERROR (connection error)
        /// [T1] Wait 2000ms (MinPollingDelayMs)
        /// [T3] Poll → ERROR
        /// [T4] Wait 3000ms (2000 * 1.5 backoff)
        /// [T7] Poll → ERROR
        /// [T8] Wait 4500ms (3000 * 1.5 backoff)
        /// ... exponential backoff up to 30s max
        /// [T...] After 5 consecutive errors, stay at 30s max delay
        /// [T...+] Poll → SUCCESS
        /// [T...+1] Reset to 2000ms delay
        /// </summary>
        public void Example9_LongPollingBehavior()
        {
            // Automatic
        }

        /// <summary>
        /// Example 10: Production Checklist
        /// </summary>
        public void Example10_ProductionChecklist()
        {
            // ✓ Replace ApiDomain with real server URL
            // ✓ Replace secret key with real auth key
            // ✓ Implement printer selector function
            // ✓ Test retry logic with printer disconnected
            // ✓ Test polling with server down
            // ✓ Monitor API response times
            // ✓ Set appropriate retry/polling delays for your system
            // ✓ Add logging/monitoring
            // ✓ Handle graceful shutdown on app close
            // ✓ Test high-load scenarios (many commands at once)
        }
    }
}
