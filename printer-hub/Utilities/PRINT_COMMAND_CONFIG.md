/**
 * Print Command Processing System - Configuration & Usage Guide
 * ============================================================
 * 
 * This system provides:
 * 1. ✓ Real API endpoint integration
 * 2. ✓ Automatic retry logic (configurable retries with exponential backoff)
 * 3. ✓ Smart long polling (avoids server overload with intelligent delays)
 * 4. ✓ Error handling (status update to 3 on failure)
 * 5. ✓ Full workflow management
 * 
 * ============================================================
 * API ENDPOINTS (Vietnamese Restaurant System)
 * ============================================================
 * 
 * GET Print Commands (Long Polling):
 *   GET https://localhost:44345/api/printcommand?branch_id=1&account_id=1
 *   Headers:
 *     - accept: text/plain
 *     - printerid: {secret_key}
 *   Response:
 *     {
 *       "statusCode": 0,
 *       "message": "string",
 *       "data": [
 *         {
 *           "id": 1,
 *           "branch_id": 1,
 *           "account_id": 1,
 *           "print_type": 1,
 *           "station_id": 1,
 *           "content_json": "...",
 *           "status": 1,
 *           "error_message": null,
 *           "printer_device_id": 1
 *         }
 *       ]
 *     }
 * 
 * Update Print Command Status (PUT):
 *   PUT https://localhost:44345/api/printcommand
 *   Headers:
 *     - accept: text/plain
 *     - printerid: {secret_key}
 *   Body:
 *     {
 *       "id": 1,
 *       "branch_id": 1,
 *       "account_id": 1,
 *       "status": 2,
 *       "error_message": null,
 *       "updated": 1713984000
 *     }
 * 
 * Status Codes:
 *   1 = Pending (chờ in)
 *   2 = Completed (đã in)
 *   3 = Failed (lỗi khi in)
 * 
 * Print Types:
 *   1 = Bill/Invoice (hóa đơn)
 *   2 = Label (tem nhãn)
 *   3 = Kitchen Receipt (phiếu chế biến)
 * 
 * ============================================================
 * CONFIGURATION SETTINGS
 * ============================================================
 * 
 * 1. PROCESSOR CONFIG (Retry Logic):
 *    - MaxRetryAttempts: 2 (số lần retry tối đa)
 *    - RetryDelayMs: 1000 (delay ban đầu giữa các retry, ms)
 *    - RetryBackoffMultiplier: 2.0 (exponential backoff)
 *    
 *    Ví dụ: Nếu retry thất bại:
 *      - Attempt 1: thất bại
 *      - Delay 1000ms, retry
 *      - Attempt 2: thất bại
 *      - Delay 2000ms (1000 * 2), retry
 *      - Attempt 3: thất bại → update status = 3
 * 
 * 2. POLLING CONFIG (Long Polling):
 *    - PollingTimeoutSeconds: 30 (timeout cho mỗi request)
 *    - MinPollingDelayMs: 2000 (delay tối thiểu giữa các poll - QUAN TRỌNG!)
 *    - MaxPollingDelayMs: 30000 (delay tối đa khi lỗi)
 *    - BackoffMultiplier: 1.5 (backoff multiplier)
 *    - ErrorThresholdForReset: 5 (số lần lỗi trước khi max delay)
 *    
 *    Ví dụ: Nếu API gặp lỗi liên tiếp:
 *      - Error 1: delay = 2000ms
 *      - Error 2: delay = 3000ms (2000 * 1.5)
 *      - Error 3: delay = 4500ms
 *      - Error 4: delay = 6750ms
 *      - Error 5: delay = 10125ms
 *      - Error 6+: delay = 30000ms (max)
 * 
 * ============================================================
 * SMART SERVER LOAD PROTECTION
 * ============================================================
 * 
 * Tránh gọi API quá nhiều:
 * 
 * 1. Minimum Polling Delay: 2 giây
 *    - Không poll API nhanh hơn 2 giây
 *    - Ngay cả khi không có lệnh, vẫn chờ 2 giây trước poll tiếp
 * 
 * 2. Exponential Backoff on Error:
 *    - Khi API gặp lỗi, delay tăng dần
 *    - Tránh "hammering" server khi server bị down
 * 
 * 3. Long Polling Timeout:
 *    - Server giữ kết nối và chỉ respond khi có dữ liệu
 *    - Hoặc timeout sau 30 giây
 *    - Hiệu quả hơn polling liên tục
 * 
 * 4. Sequential Processing:
 *    - Xử lý in từng lệnh một (không parallel)
 *    - Tránh overload máy in
 * 
 * ============================================================
 * USAGE EXAMPLE
 * ============================================================
 * 
 * Xem INTEGRATION_EXAMPLE_USAGE.cs
 * 
 * Cấu trúc:
 * 1. Khởi tạo Processor Config
 * 2. Khởi tạo Polling Config
 * 3. Khởi tạo Coordinator với printer selector function
 * 4. Start coordinator
 * 5. Subscribe to events (nếu cần)
 * 6. Stop coordinator khi tắt ứng dụng
 * 
 * ============================================================
 * KEY POINTS
 * ============================================================
 * 
 * ✓ Retry Logic:
 *   - Tự động retry 2 lần nếu in thất bại
 *   - Exponential backoff giữa các retry
 *   - Nếu vẫn thất bại → status = 3 + lưu error message
 * 
 * ✓ Long Polling:
 *   - Lấy danh sách lệnh in từ API (chỉ lệnh status = 1)
 *   - Timeout 30 giây (server không respond = no pending commands)
 *   - Minimum 2 giây delay trước poll tiếp
 * 
 * ✓ Server Load Protection:
 *   - Không poll quá nhanh
 *   - Exponential backoff khi lỗi
 *   - Sequential processing (không parallel)
 * 
 * ✓ Error Handling:
 *   - Nếu template generation thất bại → status = 3
 *   - Nếu printer không tìm thấy → status = 3
 *   - Nếu printer error sau 2 retry → status = 3
 *   - Luôn update error message trên API
 * 
 * ============================================================
 */
