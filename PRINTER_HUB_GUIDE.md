# 🖨️ Printer Hub - Hệ Thống Kết Nối Máy In

## 📋 Tóm tắt cải tiến

### ✅ Hoàn thành

1. **Tạo lớp `Printer`** - Giải quyết lỗi compilation
   - File: [printer-hub/Models/Printer.cs](printer-hub/Models/Printer.cs)
   - Tất cả properties cần thiết đã được định nghĩa

2. **Loại bỏ Zadig Approach** - Khắc phục xung đột driver
   - File cũ: `ZadigHandler.cs` → **DEPRECATED** (chỉ chứa thông báo)
   - File mới: [UsbPrinterManager.cs](UsbPrinterManager.cs)
   - **Lợi ích**: Không xung đột với ứng dụng cũ, kết nối trực tiếp qua VID/PID

---

## 🔌 Hướng Dẫn Kết Nối Máy In

### **1️⃣ Kết Nối USB (Không cần Zadig)**

#### Bước 1: Tìm VID + PID của máy in

**Cách A: Dùng Device Manager**
```
1. Kết nối máy in qua USB
2. Nhấn Win + X → Device Manager
3. Tìm máy in (hoặc "Other devices")
4. Chuột phải → Properties
5. Tab "Details" → Property dropdown → "Device Instance Path"
   Ví dụ: USB\VID_04A9&PID_2220\...
   → VID = 04A9 (hex) = 1193 (dec)
   → PID = 2220 (hex) = 8736 (dec)
```

**Cách B: Dùng PowerShell (nhanh hơn)**
```powershell
Get-PnpDevice | Where-Object {$_.FriendlyName -like "*Printer*"} | Select-Object InstanceId
```

**Cách C: Dùng Code**
```csharp
UsbPrinterManager.PrintHowToFindVidPid();  // In hướng dẫn ra console
UsbPrinterManager.ScanAllUsbDevices();     // Quét tất cả USB devices
```

#### Bước 2: Lưu VID + PID vào Printer

```csharp
var printer = new Printer
{
    PrinterName = "Canon Printer",
    PrinterVId = 1193,      // VID từ bước 1
    PrinterPId = 8736,      // PID từ bước 1
    PrinterInstanceId = "123ABC456",  // từ Device Manager
    PrinterModel = (int)CoreContant.PrinterModel.EscPos,
    PaperSizeWidth = 80,
    TypeConnect = (int)CoreContant.TypeConnect.USB,
    IsActive = true
};
```

#### Bước 3: In qua USB

```csharp
var imageUrls = new List<string> { "https://..." };
var zplDatas = new List<string>();

bool success = PrinterHelper.SendToPrinterUSB(
    printer,           // Printer đã cấu hình
    imageUrls,         // Danh sách URL ảnh in
    zplDatas,          // ZPL commands (nếu cần)
    false              // Mở ngăn tiền?
);
```

### **2️⃣ Kết Nối LAN**

```csharp
var printer = new Printer
{
    PrinterName = "Printer LAN",
    PrinterIp = "192.168.1.100",  // IP máy in
    PrinterModel = (int)CoreContant.PrinterModel.EscPos,
    PaperSizeWidth = 80,
    LanPort = 9100,  // Port mặc định
    TypeConnect = (int)CoreContant.TypeConnect.LAN,
    IsActive = true
};

PrinterHelper.SendToPrinterLAN(printer, imageUrls, zplDatas, false);
```

### **3️⃣ Kết Nối Bluetooth**

```csharp
var printer = new Printer
{
    PrinterName = "BT Printer",
    PrinterIp = "AA:BB:CC:DD:EE:FF:00001101-0000-1000-8000-00805f9b34fb",  // MAC + UUID
    PrinterModel = (int)CoreContant.PrinterModel.EscPos,
    TypeConnect = (int)CoreContant.TypeConnect.Bluetooth,
    IsActive = true
};

PrinterHelper.SendToPrinterBluetooth(printer, imageUrls, zplDatas, false);
```

### **4️⃣ Kết Nối Direct (POS - TODO)**

Cần triển khai cho máy POS có máy in tích hợp
- File sẽ được tạo: `SendToPrinterDirect()`
- Ghi chú: Chỉ yêu cầu gọi serial port hoặc API riêng

---

## 📁 Cấu Trúc Files Mới

```
printer-hub/
├── Models/
│   ├── Printer.cs          ✨ MỚI - Lớp Printer
│   ├── PrinterDevice.cs
│   ├── PrinterMode.cs
│   └── PrintCommand.cs
├── Utilities/
│   ├── PrinterHelper.cs    (Đã có methods: USB, LAN, Bluetooth)
│   ├── UriProtocolRegistrar.cs
│   └── AppDataDomainResult.cs
├── UsbPrinterManager.cs    ✨ MỚI - Quản lý USB không cần Zadig
├── ZadigHandler.cs         ⚠️ DEPRECATED - Chỉ thông báo
└── CoreConstant.cs         (Đã định nghĩa TypeConnect enum)
```

---

## 🆚 So Sánh: Zadig vs Phương Pháp Mới

| Tiêu chí | Zadig (Cũ) | LibUsbDotNet (Mới) |
|---------|------------|-------------------|
| **Cài driver** | ❌ Cần | ✅ Không cần |
| **Xung đột app** | ❌ Có | ✅ Không |
| **Độ ổn định** | ⚠️ Phụ thuộc UI automation | ✅ Cực ổn định |
| **Tốc độ** | ⚠️ Chậm (UI automation) | ✅ Nhanh |
| **Hiểu rõ VID/PID** | ❌ Tự động | ✅ Dev tự kiểm soát |

---

## 🔍 Hướng Dẫn Gỡ Lỗi

### USB không kết nối?

```csharp
// 1. Kiểm tra USB có sẵn không
bool available = UsbPrinterManager.IsUsbAvailable();

// 2. Quét tất cả thiết bị
var devices = UsbPrinterManager.ScanAllUsbDevices();

// 3. Kiểm tra thiết bị cụ thể
bool online = UsbPrinterManager.IsUsbDeviceOnline(1193, 8736);

// 4. Thử kết nối
bool connected = UsbPrinterManager.TryConnectUsbPrinter(1193, 8736);
```

### In qua LAN không hoạt động?

```csharp
// 1. Ping IP
using (var ping = new Ping())
{
    var reply = ping.Send("192.168.1.100", 1000);
    bool reachable = reply.Status == IPStatus.Success;
}

// 2. Kiểm tra port 9100
using (TcpClient client = new TcpClient())
{
    var result = client.ConnectAsync("192.168.1.100", 9100).Wait(1000);
    bool portOpen = result;
}
```

---

## 📝 Code ví dụ hoàn chỉnh

```csharp
using printer.Models;
using printer.Utilities;

// 1. Tạo printer object
var printer = new Printer
{
    Id = Guid.NewGuid(),
    PrinterName = "Xprinter XP58",
    PrinterVId = 4661,       // VID của Xprinter
    PrinterPId = 8724,       // PID của Xprinter
    PrinterInstanceId = "12345678",
    PrinterModel = (int)CoreContant.PrinterModel.EscPos,
    PaperSizeWidth = 80,
    IsColorInversion = false,
    IsActive = true,
    BranchId = Guid.NewGuid(),
    Type = (int)CoreContant.PrintType.Bill,
    TypeConnect = (int)CoreContant.TypeConnect.USB,
    IsOpenCashDrawer = false
};

// 2. Chuẩn bị ảnh in
var imageUrls = new List<string> 
{ 
    "https://example.com/bill.png" 
};

// 3. In
try
{
    bool success = PrinterHelper.SendToPrinterUSB(
        printer, 
        imageUrls, 
        new List<string>(), 
        false
    );
    
    if (success)
        Console.WriteLine("✅ In thành công!");
    else
        Console.WriteLine("❌ In thất bại!");
}
catch (Exception ex)
{
    Console.WriteLine($"❌ Lỗi: {ex.Message}");
}
```

---

## 🚀 Bước tiếp theo

- [ ] Triển khai `SendToPrinterDirect()` cho máy POS
- [ ] Tạo entry point chính (main UI / API endpoint)
- [ ] Viết tests cho các connection types
- [ ] Tạo admin panel để quản lý máy in

---

**Ngày cập nhật**: 2026-04-22  
**Phiên bản**: 1.1 (USB không cần Zadig)
