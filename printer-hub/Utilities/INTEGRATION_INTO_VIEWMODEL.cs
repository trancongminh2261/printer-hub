// ============================================================
// HOW TO INTEGRATE INTO PrinterListControlViewModel
// ============================================================
// 
// This file shows exactly where and how to add print command
// processing to your existing PrinterListControlViewModel
//

using printer.Models;
using printer.Utilities;
using printer.ViewModels;
using MonaPrinterHub.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace printer.ViewModels
{
    /// <summary>
    /// Example integration into PrinterListControlViewModel
    /// Add this to your existing ViewModel class
    /// </summary>
    public partial class PrinterListControlViewModel : ViewModelBase
    {
        // ============================================================
        // ADD THESE FIELDS TO YOUR VIEWMODEL
        // ============================================================

        private PrintCommandCoordinator _printCommandCoordinator;
        private int _printCommandsProcessed = 0;
        private int _printCommandsSucceeded = 0;
        private int _printCommandsFailed = 0;

        // ============================================================
        // ADD THIS METHOD TO YOUR VIEWMODEL
        // ============================================================

        /// <summary>
        /// Initialize print command processing
        /// Call this from your ViewModel constructor or Initialize method
        /// </summary>
        private void InitializePrintCommandProcessing()
        {
            try
            {
                if (_auth == null)
                {
                    LogMessage("⚠ Cannot initialize print commands: Auth not available");
                    return;
                }

                // Configure processor (retry logic)
                var processorConfig = new PrintCommandProcessorConfig
                {
                    ApiDomain = "https://localhost:44345", // Change to real server URL
                    MaxRetryAttempts = 2,
                    RetryDelayMs = 1000,
                    RetryBackoffMultiplier = 2.0
                };

                // Configure polling (server load protection)
                var pollingConfig = new PollingServiceConfig
                {
                    PollingTimeoutSeconds = 30,
                    MinPollingDelayMs = 2000,  // CRITICAL: Avoid server overload
                    MaxPollingDelayMs = 30000,
                    BackoffMultiplier = 1.5,
                    ErrorThresholdForReset = 5
                };

                // Create coordinator
                _printCommandCoordinator = new PrintCommandCoordinator(
                    _auth.branch_id,
                    _auth.account_id,  // or logged-in user's account_id
                    _auth.secret_key,
                    stationId => SelectPrinterForStation(stationId),
                    processorConfig,
                    pollingConfig);

                // Subscribe to events
                _printCommandCoordinator.OnProcessingStarted += OnPrintCommandStarted;
                _printCommandCoordinator.OnProcessingCompleted += OnPrintCommandCompleted;
                _printCommandCoordinator.OnProcessingError += OnPrintCommandError;

                // Start background processing
                _printCommandCoordinator.Start();

                LogMessage("✓ Print command processing initialized and started");
            }
            catch (Exception ex)
            {
                LogMessage($"✗ Error initializing print commands: {ex.Message}");
            }
        }

        /// <summary>
        /// Shutdown print command processing
        /// Call this when application closes
        /// </summary>
        private void ShutdownPrintCommandProcessing()
        {
            try
            {
                if (_printCommandCoordinator != null && _printCommandCoordinator.IsRunning)
                {
                    LogMessage("Shutting down print command processing...");
                    _printCommandCoordinator.Stop();
                    LogMessage($"✓ Print processing stopped. Processed: {_printCommandsProcessed}, " +
                               $"Succeeded: {_printCommandsSucceeded}, Failed: {_printCommandsFailed}");
                }
            }
            catch (Exception ex)
            {
                LogMessage($"Error shutting down print commands: {ex.Message}");
            }
        }

        /// <summary>
        /// Select printer for a print command based on station
        /// </summary>
        private PrinterDevice SelectPrinterForStation(int stationId)
        {
            try
            {
                // Get printer from your printer list based on station_id
                var printer = PrinterList.FirstOrDefault(p => p.station_id == stationId);

                if (printer == null)
                {
                    LogMessage($"⚠ No printer found for station {stationId}");
                    return null;
                }

                return printer;
            }
            catch (Exception ex)
            {
                LogMessage($"Error selecting printer: {ex.Message}");
                return null;
            }
        }

        // ============================================================
        // EVENT HANDLERS
        // ============================================================

        private void OnPrintCommandStarted(object sender, PrintCommand command)
        {
            _printCommandsProcessed++;
            LogMessage($"[PRINT START] Command {command.id}: " +
                      $"Type={command.print_type}, Order={command.order_id}, Station={command.station_id}");

            // Optional: Update UI to show "Printing..." status
            // You can bind to this in XAML if needed
        }

        private void OnPrintCommandCompleted(object sender, (PrintCommand Command, bool Success) result)
        {
            if (result.Success)
            {
                _printCommandsSucceeded++;
                LogMessage($"[PRINT SUCCESS] ✓ Command {result.Command.id} printed successfully");

                // Optional: Show success notification to user
                // ShowNotification($"Print {result.Command.id} completed", NotificationType.Success);
            }
            else
            {
                _printCommandsFailed++;
                LogMessage($"[PRINT FAILED] ✗ Command {result.Command.id} failed after retries " +
                          $"(Status updated to 3 on API)");

                // Optional: Show error notification to user
                // ShowNotification($"Print {result.Command.id} failed", NotificationType.Error);
            }
        }

        private void OnPrintCommandError(object sender, (PrintCommand Command, Exception Error) error)
        {
            LogMessage($"[PRINT ERROR] ✗ Command {error.Command?.id}: {error.Error?.Message}");

            // Optional: Log to file or error tracking system
            // ErrorLogger.LogException(error.Error);
        }

        // ============================================================
        // HELPER METHOD FOR LOGGING
        // ============================================================

        private void LogMessage(string message)
        {
            System.Diagnostics.Debug.WriteLine($"[PrinterListVM] {message}");
            // Optional: Also log to UI or file
        }

        // ============================================================
        // GET STATISTICS
        // ============================================================

        public (int Total, int Succeeded, int Failed) GetPrintStatistics()
        {
            return (_printCommandsProcessed, _printCommandsSucceeded, _printCommandsFailed);
        }

        public bool IsPrintCommandProcessorRunning => _printCommandCoordinator?.IsRunning ?? false;

        public (int PollingDelayMs, int ErrorCount) GetPrintProcessorStatus()
        {
            if (_printCommandCoordinator == null)
                return (0, 0);

            var (_, delayMs, errorCount) = _printCommandCoordinator.GetStatus();
            return (delayMs, errorCount);
        }

        // ============================================================
        // INTEGRATION POINTS IN YOUR EXISTING METHODS
        // ============================================================

        /// <summary>
        /// Add this to your existing GetData() method
        /// or call it from your constructor/InitializeComponent
        /// 
        /// Example:
        /// public async void GetData()
        /// {
        ///     try
        ///     {
        ///         // Your existing code...
        ///         await GetStations();
        ///         // ... fetch printers, etc
        ///         
        ///         // ADD THIS LINE:
        ///         InitializePrintCommandProcessing();
        ///     }
        ///     catch { }
        /// }
        /// </summary>
        public void AddInitializationHook()
        {
            // Uncomment in GetData():
            // InitializePrintCommandProcessing();
        }

        /// <summary>
        /// Add this to your Window closing event
        /// 
        /// Example (in MainWindow.xaml.cs):
        /// protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        /// {
        ///     var viewModel = this.DataContext as PrinterListControlViewModel;
        ///     viewModel?.ShutdownPrintCommandProcessing();
        ///     
        ///     base.OnClosing(e);
        /// }
        /// </summary>
        public void AddShutdownHook()
        {
            // Call from MainWindow.OnClosing
        }
    }
}

// ============================================================
// STEP-BY-STEP INTEGRATION INSTRUCTIONS
// ============================================================
//
// 1. COPY FIELDS (above)
//    Add these 4 lines to your PrinterListControlViewModel class:
//    - _printCommandCoordinator
//    - _printCommandsProcessed
//    - _printCommandsSucceeded
//    - _printCommandsFailed
//
// 2. COPY METHODS (above)
//    - InitializePrintCommandProcessing()
//    - ShutdownPrintCommandProcessing()
//    - SelectPrinterForStation()
//    - OnPrintCommandStarted()
//    - OnPrintCommandCompleted()
//    - OnPrintCommandError()
//    - LogMessage()
//    - GetPrintStatistics()
//    - IsPrintCommandProcessorRunning (property)
//    - GetPrintProcessorStatus()
//
// 3. CALL InitializePrintCommandProcessing()
//    In your GetData() method or ViewModel constructor:
//    
//    Example (in GetData method):
//    public async void GetData()
//    {
//        try
//        {
//            await GetStations();
//            // ... fetch other data ...
//            
//            // ADD THIS LINE:
//            InitializePrintCommandProcessing();
//        }
//        catch { }
//    }
//
// 4. CALL ShutdownPrintCommandProcessing()
//    In your MainWindow closing event:
//    
//    Example (in MainWindow.xaml.cs):
//    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
//    {
//        var viewModel = this.DataContext as PrinterListControlViewModel;
//        viewModel?.ShutdownPrintCommandProcessing();
//        base.OnClosing(e);
//    }
//
// 5. TEST IT
//    - Build solution (should compile without errors)
//    - Run application
//    - Look for debug output: "[PrinterListVM] ✓ Print command processing initialized..."
//    - Send test print command from API
//    - Watch system process it automatically
//
// ============================================================
// TROUBLESHOOTING
// ============================================================
//
// Issue: "Cannot find PrintCommandCoordinator"
//   → Add using printer.Utilities;
//
// Issue: "SelectPrinterForStation returns null"
//   → Check PrinterList has items with matching station_id
//   → Debug: add Console.WriteLine to check values
//
// Issue: "No print commands received"
//   → Check API URL: https://localhost:44345/api/printcommand
//   → Check secret_key is valid
//   → Check API server is running
//
// Issue: "Build errors"
//   → Make sure you're using .NET Framework 4.7.2+ or .NET Core 3.1+
//   → Check all using statements are present
//   → Check PrinterDevice model has station_id property
//
// ============================================================
