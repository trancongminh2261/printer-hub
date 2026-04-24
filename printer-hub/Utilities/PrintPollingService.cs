using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MonaPrinterHub.Models;
using printer.Models;

namespace printer.Utilities
{
    public class PrintPollingService
    {
        private readonly PrintCommandProcessor _processor;
        private readonly Auth _auth;
        private CancellationTokenSource _cancellationTokenSource;
        private Task _pollingTask;
        private bool _isRunning = false;

        private readonly HashSet<int> _processingCommandIds = new HashSet<int>();
        private readonly object _processingLock = new object();

        public event EventHandler<PrintCommandEventArgs> OnPrintCommandReceived;
        public event EventHandler<PrintStatusEventArgs> OnPrintStatusChanged;

        public PrintPollingService(Auth auth)
        {
            _auth = auth ?? throw new ArgumentNullException(nameof(auth));
            _processor = new PrintCommandProcessor();
        }

        public bool MarkCommandAsProcessing(int commandId)
        {
            lock (_processingLock)
            {
                if (_processingCommandIds.Contains(commandId))
                    return false;

                _processingCommandIds.Add(commandId);
                return true;
            }
        }

        public void UnmarkCommandAsProcessing(int commandId)
        {
            lock (_processingLock)
            {
                _processingCommandIds.Remove(commandId);
            }
        }

        public int GetProcessingCommandCount()
        {
            lock (_processingLock)
            {
                return _processingCommandIds.Count;
            }
        }

        public void StartPolling(int pollIntervalSeconds = 5)
        {
            if (_isRunning)
                return;

            _isRunning = true;
            _cancellationTokenSource = new CancellationTokenSource();

            _pollingTask = Task.Run(async () =>
            {
                int consecutiveErrorCount = 0;
                int maxConsecutiveErrors = 10;

                while (!_cancellationTokenSource.Token.IsCancellationRequested)
                {
                    try
                    {
                        var commands = await _processor.GetPrintCommandsAsync(
                            _auth.branch_id ?? 0,
                            _auth.account_id ?? 0,
                            _auth.secret_key.Trim(),
                            pollIntervalSeconds
                        );

                        consecutiveErrorCount = 0;

                        if (commands?.Count > 0)
                        {
                            foreach (var command in commands)
                            {
                                int cmdId = command.id ?? 0;

                                // ✅ tránh xử lý trùng
                                if (!MarkCommandAsProcessing(cmdId))
                                    continue;

                                // 🔥 xử lý async riêng từng command
                                //_ = Task.Run(async () =>
                                //{
                                    try
                                    {
                                        OnPrintCommandReceived?.Invoke(this,
                                            new PrintCommandEventArgs { Command = command });

                                        var success = await ProcessPrintAsync(command);

                                        OnPrintStatusChanged?.Invoke(this,
                                            new PrintStatusEventArgs
                                            {
                                                CommandId = cmdId,
                                                Success = success,
                                                Message = success ? "In thành công" : "In thất bại"
                                            });
                                    }
                                    catch (Exception ex)
                                    {
                                        OnPrintStatusChanged?.Invoke(this,
                                            new PrintStatusEventArgs
                                            {
                                                CommandId = cmdId,
                                                Success = false,
                                                Message = ex.Message
                                            });
                                    }
                                    finally
                                    {
                                        // ✅ luôn unmark
                                        UnmarkCommandAsProcessing(cmdId);
                                    }
                                //});
                            }
                        }
                        else
                        {
                            await Task.Delay(TimeSpan.FromSeconds(pollIntervalSeconds), _cancellationTokenSource.Token);
                        }
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        consecutiveErrorCount++;

                        if (consecutiveErrorCount >= maxConsecutiveErrors)
                            break;

                        int delaySeconds = Math.Min(pollIntervalSeconds * 2, 30);
                        await Task.Delay(TimeSpan.FromSeconds(delaySeconds), _cancellationTokenSource.Token);
                    }
                }

                _isRunning = false;
            }, _cancellationTokenSource.Token);
        }

        public void StopPolling()
        {
            if (!_isRunning)
                return;

            _cancellationTokenSource?.Cancel();
            _pollingTask?.Wait(TimeSpan.FromSeconds(5));
            _cancellationTokenSource?.Dispose();
            _isRunning = false;
        }

        public async Task<bool> ProcessPrintAsync(PrintCommand command)
        {
            try
            {
                return await _processor.ProcessPrintCommandAsync(
                    command,
                    _auth.secret_key.Trim(),
                    _auth.branch_id ?? 0,
                    _auth.account_id ?? 0
                );
            }
            catch
            {
                return false;
            }
        }

        public bool IsRunning => _isRunning;
    }

    public class PrintCommandEventArgs : EventArgs
    {
        public PrintCommand Command { get; set; }
    }

    public class PrintStatusEventArgs : EventArgs
    {
        public int CommandId { get; set; }
        public bool Success { get; set; }
        public string Message { get; set; }
    }
}


//using System;
//using System.Collections.Generic;
//using System.Linq;
//using System.Threading;
//using System.Threading.Tasks;
//using MonaPrinterHub.Models;
//using printer.Models;

//namespace printer.Utilities
//{
//    /// <summary>
//    /// Background service for print command polling (long polling)
//    /// Thay thế cho socket connection
//    /// 
//    /// Tính năng:
//    /// - Long polling các lệnh in từ API
//    /// - Dedup commands đang xử lý (tránh xử lý lệnh 2 lần)
//    /// - Event-driven architecture
//    /// </summary>
//    public class PrintPollingService
//    {
//        private readonly PrintCommandProcessor _processor;
//        private readonly Auth _auth;
//        private CancellationTokenSource _cancellationTokenSource;
//        private Task _pollingTask;
//        private bool _isRunning = false;

//        // Tracking để tránh xử lý lệnh trùng lặp
//        // Lưu id của các lệnh đang xử lý
//        private readonly HashSet<int> _processingCommandIds = new HashSet<int>();
//        private readonly object _processingLock = new object();

//        public event EventHandler<PrintCommandEventArgs> OnPrintCommandReceived;
//        public event EventHandler<PrintStatusEventArgs> OnPrintStatusChanged;

//        public PrintPollingService(Auth auth)
//        {
//            _auth = auth ?? throw new ArgumentNullException(nameof(auth));
//            _processor = new PrintCommandProcessor();
//        }

//        /// <summary>
//        /// Kiểm tra command có đang xử lý không
//        /// </summary>
//        public bool IsCommandProcessing(int commandId)
//        {
//            lock (_processingLock)
//            {
//                return _processingCommandIds.Contains(commandId);
//            }
//        }

//        /// <summary>
//        /// Đánh dấu command bắt đầu xử lý
//        /// </summary>
//        public bool MarkCommandAsProcessing(int commandId)
//        {
//            lock (_processingLock)
//            {
//                if (_processingCommandIds.Contains(commandId))
//                {
//                    System.Diagnostics.Debug.WriteLine($"[PrintPollingService] ⚠️ Command {commandId} đang được xử lý rồi - bỏ qua");
//                    return false; // Đã có lệnh khác xử lý
//                }

//                _processingCommandIds.Add(commandId);
//                System.Diagnostics.Debug.WriteLine($"[PrintPollingService] Đánh dấu command {commandId} đang xử lý (tổng: {_processingCommandIds.Count})");
//                return true; // Mới bắt đầu xử lý
//            }
//        }

//        /// <summary>
//        /// Bỏ dấu command đã xử lý xong
//        /// </summary>
//        public void UnmarkCommandAsProcessing(int commandId)
//        {
//            lock (_processingLock)
//            {
//                bool removed = _processingCommandIds.Remove(commandId);
//                if (removed)
//                {
//                    System.Diagnostics.Debug.WriteLine($"[PrintPollingService] Hoàn thành xử lý command {commandId} (tổng còn: {_processingCommandIds.Count})");
//                }
//            }
//        }

//        /// <summary>
//        /// Lấy số lượng command đang xử lý
//        /// </summary>
//        public int GetProcessingCommandCount()
//        {
//            lock (_processingLock)
//            {
//                return _processingCommandIds.Count;
//            }
//        }

//        /// <summary>
//        /// Start long polling for print commands
//        /// </summary>
//        public void StartPolling(int pollIntervalSeconds = 5)
//        {
//            if (_isRunning)
//                return;

//            _isRunning = true;
//            _cancellationTokenSource = new CancellationTokenSource();

//            _pollingTask = Task.Run(async () =>
//            {
//                int consecutiveErrorCount = 0;
//                int maxConsecutiveErrors = 10;

//                while (!_cancellationTokenSource.Token.IsCancellationRequested)
//                {
//                    try
//                    {
//                        // Get pending print commands
//                        var commands = await _processor.GetPrintCommandsAsync(
//                            _auth.branch_id ?? 0,
//                            _auth.account_id ?? 0,
//                            _auth.secret_key.Trim(),
//                            pollIntervalSeconds
//                        );

//                        // Reset error counter on any successful call (including timeout)
//                        consecutiveErrorCount = 0;

//                        if (commands?.Count > 0)
//                        {
//                            var processingCount = GetProcessingCommandCount();
//                            System.Diagnostics.Debug.WriteLine($"[PrintPollingService] Nhận {commands.Count} lệnh, đang xử lý: {processingCount}");

//                            foreach (var command in commands)
//                            {
//                                int cmdId = command.id ?? 0;

//                                // CRITICAL: Kiểm tra command đã đang xử lý không
//                                if (IsCommandProcessing(cmdId))
//                                {
//                                    System.Diagnostics.Debug.WriteLine($"[PrintPollingService] ⚠️ Bỏ qua command {cmdId} - đang xử lý");
//                                    continue; // Skip command này
//                                }

//                                // Fire event, nhưng không await (bất đồng bộ)
//                                try
//                                {
//                                    OnPrintCommandReceived?.Invoke(this, new PrintCommandEventArgs { Command = command });
//                                }
//                                catch (Exception eventEx)
//                                {
//                                    System.Diagnostics.Debug.WriteLine($"[PrintPollingService] ❌ Error in handler for command {cmdId}: {eventEx.Message}");
//                                }
//                            }
//                        }

//                        // Wait trước lần poll tiếp theo
//                        if (commands?.Count == 0)
//                        {
//                            await Task.Delay(TimeSpan.FromSeconds(pollIntervalSeconds), _cancellationTokenSource.Token);
//                        }
//                    }
//                    catch (OperationCanceledException)
//                    {
//                        break;
//                    }
//                    catch (Exception ex)
//                    {
//                        consecutiveErrorCount++;
//                        System.Diagnostics.Debug.WriteLine($"[PrintPollingService] ❌ Error #{consecutiveErrorCount}: {ex.GetType().Name} - {ex.Message}");

//                        if (consecutiveErrorCount >= maxConsecutiveErrors)
//                        {
//                            System.Diagnostics.Debug.WriteLine($"[PrintPollingService] Too many errors, stopping");
//                            break;
//                        }

//                        int delaySeconds = Math.Min(pollIntervalSeconds * 2, 30);
//                        await Task.Delay(TimeSpan.FromSeconds(delaySeconds), _cancellationTokenSource.Token);
//                    }
//                }

//                _isRunning = false;
//            }, _cancellationTokenSource.Token);
//        }

//        /// <summary>
//        /// Stop polling
//        /// </summary>
//        public void StopPolling()
//        {
//            if (!_isRunning)
//                return;

//            _cancellationTokenSource?.Cancel();
//            _pollingTask?.Wait(TimeSpan.FromSeconds(5));
//            _cancellationTokenSource?.Dispose();
//            _isRunning = false;
//        }

//        /// <summary>
//        /// Process print command with printer
//        /// </summary>
//        public async Task<bool> ProcessPrintAsync(PrintCommand command, PrinterDevice printer)
//        {
//            try
//            {
//                var success = await _processor.ProcessPrintCommandAsync(command, printer, _auth.secret_key.Trim(), _auth.branch_id ?? 0, _auth.account_id ?? 0);

//                OnPrintStatusChanged?.Invoke(this, new PrintStatusEventArgs
//                {
//                    CommandId = command.id ?? 0,
//                    Success = success,
//                    Message = success ? "In thành công" : "In thất bại"
//                });

//                return success;
//            }
//            catch (Exception ex)
//            {
//                OnPrintStatusChanged?.Invoke(this, new PrintStatusEventArgs
//                {
//                    CommandId = command.id ?? 0,
//                    Success = false,
//                    Message = $"Exception: {ex.Message}"
//                });

//                return false;
//            }
//        }

//        public bool IsRunning => _isRunning;

//        /// <summary>
//        /// Lấy status của polling service (debug)
//        /// </summary>
//        public string GetStatusInfo()
//        {
//            int processingCount = GetProcessingCommandCount();
//            return $"Polling: {(_isRunning ? "✓ Active" : "✗ Stopped")}, Processing: {processingCount} commands";
//        }
//    }

//    /// <summary>
//    /// Event args for print command received
//    /// </summary>
//    public class PrintCommandEventArgs : EventArgs
//    {
//        public PrintCommand Command { get; set; }
//    }

//    /// <summary>
//    /// Event args for print status changed
//    /// </summary>
//    public class PrintStatusEventArgs : EventArgs
//    {
//        public int CommandId { get; set; }
//        public bool Success { get; set; }
//        public string Message { get; set; }
//    }
//}
