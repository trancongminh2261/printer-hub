# 🖨️ Printer Hub - Phiên Bản 1.2
## Sử dụng PrinterDevice + USB 2 Cách Kết Nối

**Ngày cập nhật**: 2026-04-22

---

## 📋 Thay Đổi Chính

✅ **Chuyển sang dùng `PrinterDevice`** (đã có sẵn, snake_case)
- Loại bỏ `Printer` class mới tạo
- Thống nhất format với API (snake_case)

✅ **USB: 2 cách kết nối**
1. **Direct Driver** (Windows Printer) - Nếu cài driver
2. **LibUsbDotNet** (USB trực tiếp) - Nếu không cài driver

✅ **Loại bỏ Zadig hoàn toàn**
- Không xung đột với app cũ
- An toàn, ổn định

---

## 📦 PrinterDevice - Model Chính

Tất cả máy in cấu hình qua `PrinterDevice`:

```csharp
var printer = new PrinterDevice
{
    // === Cơ bản ===
    id = Guid.NewGuid(),
    printer_name = "Xprinter XP58",         // Tên máy in
    type = 1,                                // 1=Hóa đơn, 2=Tem, 3=KOT
    paper_size_width = 80,                  // 80/58/50/40 (mm)
    paper_size_height = 150,                // Chiều cao (mm)
    type_connect = 1,                       // 1=USB, 2=LAN, 3=BT, 4=Direct
    
    // === Printer Mode ===
    printer_mode = 1,                       // 1=ESC, 2=ZPL, 3=TSPL, 4=GSv0
    is_color_inversion = false,             // Đảo màu?
    is_open_cash_drawer = false,            // Mở ngăn tiền?
    
    // === USB: Cách 1 - Driver sẵn có ===
    is_direct_driver = true,                // Dùng Windows Printer
    
    // === USB: Cách 2 - LibUsbDotNet ===
    printer_vid = 0x04A9,                   // Vendor ID
    printer_pid = 0x2220,                   // Product ID
    printer_instance_id = "123ABC",         // Instance ID
    
    // === LAN/Bluetooth ===
    printer_ip = "192.168.1.100",           // IP hoặc MAC
    lan_port = 9100,                        // Port (LAN)
    
    // === Khác ===
    is_active = true,
    branch_id = Guid.NewGuid(),
    connection_timeout = 5000
};
```

---

## 🔌 USB Connection

### Cách 1: Direct Driver (Dùng Windows Printer)

**Khi nào:**
- Máy in cài driver sẵn
- Muốn dùng lệnh của hãng
- Đơn giản nhất

**Cấu hình:**
```csharp
var printer = new PrinterDevice
{
    printer_name = "Canon LBP6030",    // Tên trong Device Manager
    type_connect = 1,                  // USB
    is_direct_driver = true,           // ← Chính cái này!
    paper_size_width = 80,
    printer_mode = 1,                  // ESC/POS
    is_active = true
};

PrinterHelper.SendToPrinterUSB(printer, imageUrls, zplDatas, false);
```

**Lợi ích:**
- ✅ Không cần VID/PID
- ✅ Dùng driver gốc
- ✅ Hỗ trợ tính năng đặc biệt

---

### Cách 2: USB Trực Tiếp (LibUsbDotNet)

**Khi nào:**
- Máy in không cài driver Windows
- Kết nối USB mà không cài gì thêm
- Không dùng Zadig

**Bước 1: Tìm VID + PID**

Mở Device Manager (Win + X):
```
USB\VID_04A9&PID_2220\...
       ↓        ↓
      VID     PID
```

Hoặc PowerShell:
```powershell
Get-PnpDevice | Where {$_.FriendlyName -like "*Printer*"} | Select InstanceId
```

**Bước 2: Cấu hình**
```csharp
var printer = new PrinterDevice
{
    printer_name = "Xprinter XP58",
    printer_vid = 0x04A9,              // VID (hex)
    printer_pid = 0x2220,              // PID (hex)
    printer_instance_id = "123ABC456", // Từ Device Manager
    type_connect = 1,                  // USB
    is_direct_driver = false,          // ← USB trực tiếp!
    paper_size_width = 80,
    printer_mode = 1,
    is_active = true
};

PrinterHelper.SendToPrinterUSB(printer, imageUrls, zplDatas, false);
```

---

## 📡 LAN Connection

```csharp
var printer = new PrinterDevice
{
    printer_name = "Printer LAN",
    printer_ip = "192.168.1.100",
    lan_port = 9100,                   // Mặc định
    type_connect = 2,                  // LAN
    paper_size_width = 80,
    printer_mode = 1,
    is_active = true
};

PrinterHelper.SendToPrinterLAN(printer, imageUrls, zplDatas, false);
```

**Kiểm tra:**
```powershell
# Ping IP
ping 192.168.1.100

# Kiểm tra port
Test-NetConnection 192.168.1.100 -Port 9100
```

---

## 📱 Bluetooth Connection

```csharp
var printer = new PrinterDevice
{
    printer_name = "BT Printer",
    printer_ip = "AA:BB:CC:DD:EE:FF:00001101-0000-1000-8000-00805f9b34fb",
    //                  ↑ MAC        ↑ UUID (RFCOMM)
    type_connect = 3,                  // Bluetooth
    paper_size_width = 80,
    printer_mode = 1,
    is_active = true
};

PrinterHelper.SendToPrinterBluetooth(printer, imageUrls, zplDatas, false);
```

---

## 🎯 Direct/POS (TODO)

Cho máy POS có máy in tích hợp:

```csharp
var printer = new PrinterDevice
{
    printer_name = "POS Printer",
    type_connect = 4,  // Direct
    // Config khác tùy loại POS
};
```

---

## 📝 Code Ví Dụ Hoàn Chỉnh

```csharp
using MonaPrinterHub.Models;
using printer.Utilities;

// === Cấu hình ===
var printer = new PrinterDevice
{
    id = Guid.NewGuid(),
    printer_name = "Xprinter XP58",
    printer_vid = 0x04A9,
    printer_pid = 0x2220,
    printer_instance_id = "123ABC456",
    paper_size_width = 80,
    printer_mode = 1,           // ESC/POS
    type_connect = 1,           // USB
    is_direct_driver = false,   // LibUsbDotNet
    is_color_inversion = false,
    is_open_cash_drawer = false,
    is_active = true,
    branch_id = Guid.NewGuid()
};

// === Chuẩn bị ảnh ===
var imageUrls = new List<string> 
{ 
    "https://example.com/bill.png" 
};

// === In ===
try
{
    bool success = PrinterHelper.SendToPrinterUSB(
        printer,
        imageUrls,
        new List<string>(),  // ZPL (nếu cần)
        false                // Mở ngăn tiền?
    );
    
    Console.WriteLine(success ? "✅ In thành công!" : "❌ In thất bại!");
}
catch (Exception ex)
{
    Console.WriteLine($"❌ Lỗi: {ex.Message}");
}
```

---

## 🔍 Gỡ Lỗi USB

```csharp
// 1. Quét tất cả USB devices
var devices = UsbPrinterManager.ScanAllUsbDevices();

// 2. Kiểm tra thiết bị cụ thể
bool online = UsbPrinterManager.IsUsbDeviceOnline(0x04A9, 0x2220);

// 3. Thử kết nối
bool connected = UsbPrinterManager.TryConnectUsbPrinter(0x04A9, 0x2220);
```

---

## 📊 So Sánh USB Methods

| Tiêu chí | Direct Driver | LibUsbDotNet |
|---------|-------------|------------|
| **Cài driver** | ✅ Windows | ❌ Không cần |
| **Cấu hình** | Tên in | VID/PID |
| **Hiệu suất** | Cao | Cao |
| **Dùng khi** | Có driver | Không driver |

---

## 📁 Cấu Trúc Files

```
printer-hub/
├── Models/
│   ├── PrinterDevice.cs    ✨ Model chính (snake_case)
│   ├── PrinterMode.cs
│   └── PrintCommand.cs
├── Utilities/
│   ├── PrinterHelper.cs    (USB/LAN/BT methods)
│   └── ...
├── UsbPrinterManager.cs    (Hỗ trợ USB, quét devices)
├── ZadigHandler.cs         (⚠️ DEPRECATED)
└── Printer.cs              (⚠️ Không dùng - xóa sau)
```

---

## 🚀 Tiếp Theo

- [ ] Triển khai Direct/POS
- [ ] API endpoint quản lý máy in
- [ ] UI cấu hình máy in
- [ ] Unit tests
