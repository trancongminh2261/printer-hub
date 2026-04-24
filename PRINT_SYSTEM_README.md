# PrintHub v1.2 - Print Command Architecture

## Overview

The system has migrated from **socket-based (SignalR)** to **long polling** architecture:
- **Old**: WebSocket MessageData → Real-time push
- **New**: HTTP long polling PrintCommand → API-driven queue

## Architecture Components

### 1. **Models**

#### PrintCommand (Models/PrintCommand.cs)
- **Purpose**: Queue item representing a print job
- **Key Fields**:
  - id: Command ID
  - order_id: Associated order
  - order_detail_id: Optional item detail (for labels)
  - print_type: 1=Bill, 2=Label, 3=KitchenReceipt
  - content_json: Serialized OrderInvoiceDataDto (invoice data)
  - printer_device_id: Target printer
  - station_id: Optional kitchen station
  - status: 1=Pending, 2=Completed, 3=Failed
  - error_message: Failure reason
  - etry_count: Retry attempts

#### OrderInvoiceDataDto (Models/OrderInvoiceDataDto.cs)
- **Purpose**: Complete invoice data for rendering receipts
- **Structure**:
  \\\
  {
    order: { id, code, total_price, paid, vat, delivery_fee, discount, ... },
    branch: { id, name, address, phone, ... },
    table: { id, name, ... },
    customer: { id, name, phone, ... },
    order_details: [
      {
        id, dish_name, quantity, unit_price,
        toppings: [{ id, name, price, ... }]
      }
    ]
  }
  \\\

#### PrinterDevice (Models/PrinterDevice.cs)
- **Purpose**: Unified printer configuration
- **Connection Types**: 1=USB, 2=LAN, 3=Bluetooth
- **Key Fields**: printer_name, type, paper_size_width, paper_size_height, printer_vid, printer_pid, lan_port, etc.

### 2. **Services**

#### PrintCommandProcessor (Utilities/PrintCommandProcessor.cs)
- **Methods**:
  - \ProcessPrintCommandAsync(command, printer, secretKey)\: Main workflow
    1. Parse \content_json\ → OrderInvoiceDataDto
    2. Generate template (Bill/Label/KitchenReceipt)
    3. Send to printer (USB/LAN/Bluetooth)
    4. Update status on API (success/failure)
  
  - \UpdatePrintStatusAsync(commandId, status, errorMessage, secretKey)\: PATCH to API
  
  - \GetPrintCommandsAsync(branchId, secretKey, timeoutSeconds)\: Long polling GET

#### PrintPollingService (Utilities/PrintPollingService.cs)
- **Purpose**: Background worker for continuous polling
- **Methods**:
  - \StartPolling(pollIntervalSeconds)\: Start background task
  - \StopPolling()\: Stop gracefully
  - \ProcessPrintAsync(command, printer)\: Process single command
- **Events**:
  - \OnPrintCommandReceived\: When commands arrive
  - \OnPrintStatusChanged\: When print status updates

#### PrintTemplateGenerator (Utilities/PrintTemplateGenerator.cs)
- **Methods**:
  - \GenerateBillTemplate(OrderInvoiceDataDto)\: Full invoice receipt
  - \GenerateLabelTemplate(OrderInvoiceDataDto, detail)\: Single item label
  - \GenerateKitchenReceiptTemplate(OrderInvoiceDataDto)\: Kitchen order sheet
- **Features**:
  - Line-based text output (80mm width)
  - CenterText(), WrapText(), FormatPrice() helpers
  - Formatted prices with Vietnamese currency (₫)

## Workflow

### Long Polling Flow

\\\
┌─────────────────────────────────────────────────────────────┐
│ PrintPollingService (Background Task)                        │
├─────────────────────────────────────────────────────────────┤
│ 1. Every 5 seconds (configurable)                            │
│ 2. Call GetPrintCommandsAsync(branch_id, secret_key)         │
│ 3. Wait up to 30 seconds for API response                    │
│ 4. If timeout = no commands (normal) → retry after 5 sec     │
│ 5. If commands arrive → Fire OnPrintCommandReceived event    │
└─────────────────────────────────────────────────────────────┘
                          ↓
┌─────────────────────────────────────────────────────────────┐
│ MainWindowViewModel (UI Thread)                              │
├─────────────────────────────────────────────────────────────┤
│ 1. Receive OnPrintCommandReceived event                      │
│ 2. Get printer device for command                            │
│ 3. Log to UI and show balloon notification                   │
│ 4. Call ProcessPrintAsync(command, printer)                  │
└─────────────────────────────────────────────────────────────┘
                          ↓
┌─────────────────────────────────────────────────────────────┐
│ PrintCommandProcessor.ProcessPrintCommandAsync()             │
├─────────────────────────────────────────────────────────────┤
│ 1. Parse content_json → OrderInvoiceDataDto                  │
│ 2. Generate template based on print_type                    │
│ 3. Convert template → image/ESC-POS commands (TODO)          │
│ 4. Send to printer (USB/LAN/BT)                              │
│ 5. Update status on API:                                     │
│    - Success: status=2 (Completed)                           │
│    - Failure: status=3 (Failed) + error_message              │
└─────────────────────────────────────────────────────────────┘
\\\

## API Integration

### GET - Long Polling (Get Pending Commands)

\\\
GET /api/v1/print-commands?branch_id={id}&status=1&timeout={seconds}
Authorization: Bearer {secretKey}

Response 200:
{
  \"data\": [
    {
      \"id\": 123,
      \"order_id\": 456,
      \"order_detail_id\": 789,
      \"print_type\": 1,
      \"content_json\": \"{...OrderInvoiceDataDto...}\",
      \"printer_device_id\": 10,
      \"station_id\": 5,
      \"status\": 1,
      \"retry_count\": 0,
      \"created_at\": 1234567890,
      \"updated_at\": 1234567890
    }
  ],
  \"message\": \"Success\",
  \"code\": 0
}
\\\

### PATCH - Update Print Status

\\\
PATCH /api/v1/print-commands/{id}/status
Authorization: Bearer {secretKey}
Content-Type: application/json

Request:
{
  \"status\": 2,
  \"error_message\": null,
  \"updated_at\": 1234567890
}

Response 200:
{
  \"data\": { ... },
  \"message\": \"Status updated\",
  \"code\": 0
}
\\\

## Implementation Steps

### Step 1: Update API Endpoints
Replace fake endpoints in **PrintCommandProcessor.cs**:
- \_apiDomain\: Replace \"https://api.mona-restaurant.local\" with real domain
- \_updateStatusEndpoint\: Replace \"/api/v1/print-commands/{id}/status\" with real path

### Step 2: Add to MainWindowViewModel
See **INTEGRATION_EXAMPLE.cs** for detailed code:
1. Create PrintPollingService in constructor
2. Call InitializePrintPolling() on app startup
3. Implement HandlePrintCommandReceived() handler
4. Get printer device for each command
5. Log results to UI

### Step 3: Connect to Printer Hardware
- Verify PrinterHelper methods exist and work:
  - PrinterHelper.SendToPrinterUSB()
  - PrinterHelper.SendToPrinterLAN()
  - PrinterHelper.SendToPrinterBluetooth()
- Templates are generated as text lines (80mm width)
- Need to convert text → image OR text → ESC/POS commands

### Step 4: Test with Real API
1. Configure real API endpoints
2. Set real secret key in Tenant
3. Set real branch_id
4. Send test PrintCommand to API
5. Verify:
   - Command received and processed
   - Printer output correct format
   - Status updates reflected on API

## Known Issues / TODO

### High Priority
1. **Image/ESC-POS Conversion**: PrintTemplateGenerator outputs text lines, need to convert to printer-compatible format
   - Option A: Convert text to image (Bitmap) and use PrinterHelper.ConvertImageToEscPos_80()
   - Option B: Generate ESC/POS commands directly from text

2. **Real API Endpoints**: Currently using fake domain/paths in PrintCommandProcessor
   - Replace with actual API server URLs when available

### Medium Priority
1. **Printer Device Routing**: GetPrinterForCommandAsync() needs to fetch printer from API by printer_device_id or station_id
2. **Retry Logic**: Implement automatic retry for failed prints using retry_count field
3. **Error Handling**: Enhanced error messages for different failure scenarios (printer offline, paper empty, etc.)

### Low Priority
1. **Unit Tests**: Add tests for template generation and status updates
2. **Performance**: Monitor polling frequency and adjust based on load
3. **Logging**: Enhance debug logging for troubleshooting

## File Locations

- Models: \printer-hub/Models/\
  - PrintCommand.cs
  - OrderInvoiceDataDto.cs
  - PrinterDevice.cs
  - MessageData.cs

- Services: \printer-hub/Utilities/\
  - PrintCommandProcessor.cs
  - PrintPollingService.cs
  - PrintTemplateGenerator.cs
  - PrinterHelper.cs (existing)

- UI: \printer-hub/ViewModels/\
  - MainWindowViewModel.cs (needs integration)

## Configuration

### In Tenant class
\\\csharp
public class Tenant
{
    public string BranchId { get; set; }          // Branch ID for polling
    public string SecretKey { get; set; }         // API authorization
    public int PollingIntervalSeconds { get; set; } = 5; // Poll frequency
}
\\\

### In MainWindowViewModel
\\\csharp
// Call this on app startup
var pollingService = new PrintPollingService(this.Tenant);
pollingService.StartPolling(pollIntervalSeconds: 5);
\\\

## Contact & Support

For questions about this architecture, refer to:
- User conversation summary (token 1-500 shows evolution from socket → long polling)
- Detailed implementation in PrintCommandProcessor and PrintPollingService
- Template samples in PrintTemplateGenerator
