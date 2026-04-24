using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MonaPrinterHub.Models;
using printer.Models;

namespace printer.Utilities
{
    /// <summary>
    /// Configuration cho long polling
    /// </summary>
    public class PollingServiceConfig
    {
        /// <summary>
        /// Timeout cho mỗi lần polling (giây, mặc định: 30)
        /// </summary>
        public int PollingTimeoutSeconds { get; set; } = 30;

        /// <summary>
        /// Delay tối thiểu giữa các lần poll (milliseconds, mặc định: 2000ms = 2 giây)
        /// Tránh call server quá nhiều
        /// </summary>
        public int MinPollingDelayMs { get; set; } = 2000;

        /// <summary>
        /// Delay tối đa giữa các lần poll (milliseconds, mặc định: 30000ms = 30 giây)
        /// Sử dụng khi server lỗi
        /// </summary>
        public int MaxPollingDelayMs { get; set; } = 30000;

        /// <summary>
        /// Multiplier cho backoff exponential khi lỗi (mặc định: 1.5)
        /// </summary>
        public double BackoffMultiplier { get; set; } = 1.5;

        /// <summary>
        /// Số lần lỗi liên tiếp trước khi reset backoff
        /// </summary>
        public int ErrorThresholdForReset { get; set; } = 5;
    }

    /// <summary>
    /// Event args khi nhận được lệnh in
    /// </summary>
    public class PrintCommandsReceivedEventArgs : EventArgs
    {
        public List<PrintCommand> Commands { get; set; }
        public DateTime ReceivedTime { get; set; }
    }

    /// <summary>
    /// Service xử lý long polling cho print commands
    /// - Tránh call API quá nhiều (min delay 2 giây)
    /// - Exponential backoff khi lỗi
    /// - Reset backoff khi thành công
    /// </summary>
    public class PrintCommandPollingService
    {
        private readonly PrintCommandProcessor _processor;
        private readonly PollingServiceConfig _config;
        private CancellationTokenSource _cancellationTokenSource;
        private Task _pollingTask;
        private int _errorCount = 0;
        private int _currentDelayMs;
        private bool _isRunning = false;

        public event EventHandler<PrintCommandsReceivedEventArgs> OnPrintCommandsReceived;
        public event EventHandler<Exception> OnPollingError;

        public PrintCommandPollingService(
            PrintCommandProcessor processor,
            PollingServiceConfig config = null)
        {
            _processor = processor ?? throw new ArgumentNullException(nameof(processor));
            _config = config ?? new PollingServiceConfig();
            _currentDelayMs = _config.MinPollingDelayMs;
        }

        /// <summary>
        /// Start long polling
        /// </summary>
        public void StartPolling(int branchId, int accountId, string secretKey)
        {
            if (_isRunning)
                return;

            _isRunning = true;
            _cancellationTokenSource = new CancellationTokenSource();
            _errorCount = 0;
            _currentDelayMs = _config.MinPollingDelayMs;

            _pollingTask = Task.Run(() => PollingLoop(branchId, accountId, secretKey, _cancellationTokenSource.Token));
            LogMessage("✓ Long polling started");
        }

        /// <summary>
        /// Stop long polling
        /// </summary>
        public void StopPolling()
        {
            if (!_isRunning)
                return;

            _isRunning = false;
            _cancellationTokenSource?.Cancel();
            _pollingTask?.Wait(TimeSpan.FromSeconds(5));
            LogMessage("✓ Long polling stopped");
        }

        /// <summary>
        /// Main polling loop
        /// </summary>
        private async Task PollingLoop(int branchId, int accountId, string secretKey, CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested && _isRunning)
            {
                try
                {
                    // Respects minimum delay to avoid server overload
                    await Task.Delay(_currentDelayMs, cancellationToken);

                    // Get print commands
                    var commands = await _processor.GetPrintCommandsAsync(
                        branchId,
                        accountId,
                        secretKey,
                        _config.PollingTimeoutSeconds);

                    if (commands != null && commands.Count > 0)
                    {
                        // Reset error count on success
                        _errorCount = 0;
                        _currentDelayMs = _config.MinPollingDelayMs;

                        LogMessage($"✓ Received {commands.Count} print command(s)");

                        // Raise event
                        OnPrintCommandsReceived?.Invoke(this, new PrintCommandsReceivedEventArgs
                        {
                            Commands = commands,
                            ReceivedTime = DateTime.Now
                        });
                    }
                    else
                    {
                        LogMessage("ℹ No commands received (timeout expected)");
                    }
                }
                catch (OperationCanceledException)
                {
                    // Expected when polling is stopped
                    break;
                }
                catch (Exception ex)
                {
                    _errorCount++;
                    LogMessage($"⚠ Polling error ({_errorCount}): {ex.Message}");

                    OnPollingError?.Invoke(this, ex);

                    // Exponential backoff on error
                    if (_errorCount >= _config.ErrorThresholdForReset)
                    {
                        // After multiple errors, use max delay
                        _currentDelayMs = _config.MaxPollingDelayMs;
                        LogMessage($"✗ Multiple errors detected, backing off to {_currentDelayMs}ms");
                    }
                    else
                    {
                        _currentDelayMs = Math.Min(
                            (int)(_currentDelayMs * _config.BackoffMultiplier),
                            _config.MaxPollingDelayMs);
                        LogMessage($"⏱ Backoff delay increased to {_currentDelayMs}ms");
                    }
                }
            }

            _isRunning = false;
            LogMessage("✓ Polling loop ended");
        }

        /// <summary>
        /// Check if currently polling
        /// </summary>
        public bool IsRunning => _isRunning;

        /// <summary>
        /// Get current polling delay
        /// </summary>
        public int CurrentDelayMs => _currentDelayMs;

        /// <summary>
        /// Get current error count
        /// </summary>
        public int ErrorCount => _errorCount;

        /// <summary>
        /// Helper method for logging
        /// </summary>
        private void LogMessage(string message)
        {
            System.Diagnostics.Debug.WriteLine($"[PrintCommandPollingService] {message}");
        }
    }
}
