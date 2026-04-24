# 🚀 Quick Start - Printer Hub v1.2

## USB Connection - 2 Cách

### ✅ Cách 1: Direct Driver (Windows Printer)

```csharp
var printer = new PrinterDevice
{
    printer_name = "Canon LBP6030",  // Tên trong Windows
    type_connect = 1,                // USB
    is_direct_driver = true,         // ← KEY!
    paper_size_width = 80,
    printer_mode = 1,
    is_active = true
};

PrinterHelper.SendToPrinterUSB(printer, imageUrls, zplDatas, false);
```

**Khi nào dùng:**
- ✅ Máy in cài driver sẵn
- ✅ Muốn dùng lệnh của hãng
- ✅ Dễ nhất

---

### ✅ Cách 2: USB Direct (LibUsbDotNet)

```csharp
// 1️⃣ Tìm VID/PID: Device Manager → Details → Device Instance Path
//    USB\VID_04A9&PID_2220\... → VID=04A9, PID=2220

var printer = new PrinterDevice
{
    printer_name = "Xprinter",
    printer_vid = 0x04A9,              // VID
    printer_pid = 0x2220,              // PID
    printer_instance_id = "123ABC456", // Từ Device Manager
    type_connect = 1,                  // USB
    is_direct_driver = false,          // ← KEY!
    paper_size_width = 80,
    printer_mode = 1,
    is_active = true
};

PrinterHelper.SendToPrinterUSB(printer, imageUrls, zplDatas, false);
```

**Khi nào dùng:**
- ✅ Máy in KHÔNG cài driver
- ✅ Không cần Zadig!
- ✅ An toàn, ổn định

---

## LAN Connection

```csharp
var printer = new PrinterDevice
{
    printer_name = "Printer LAN",
    printer_ip = "192.168.1.100",
    lan_port = 9100,
    type_connect = 2,
    paper_size_width = 80,
    printer_mode = 1,
    is_active = true
};

PrinterHelper.SendToPrinterLAN(printer, imageUrls, zplDatas, false);
```

---

## Bluetooth Connection

```csharp
var printer = new PrinterDevice
{
    printer_name = "BT Printer",
    printer_ip = "AA:BB:CC:DD:EE:FF:00001101-0000-1000-8000-00805f9b34fb",
    type_connect = 3,
    paper_size_width = 80,
    printer_mode = 1,
    is_active = true
};

PrinterHelper.SendToPrinterBluetooth(printer, imageUrls, zplDatas, false);
```

---

## In

```csharp
var imageUrls = new List<string> { "https://..." };
var zplDatas = new List<string>();

bool success = PrinterHelper.SendToPrinterUSB(
    printer,      // PrinterDevice
    imageUrls,    // ảnh
    zplDatas,     // ZPL commands (optional)
    false         // mở ngăn tiền?
);

if (success)
    Console.WriteLine("✅ In thành công!");
else
    Console.WriteLine("❌ In thất bại!");
```

---

## PrinterDevice Fields

```csharp
new PrinterDevice
{
    // === Cơ bản ===
    id = Guid.NewGuid(),
    printer_name = "...",
    type = 1,                    // 1=Bill, 2=Label, 3=KOT
    paper_size_width = 80,       // 80/58/50/40
    type_connect = 1,            // 1=USB, 2=LAN, 3=BT, 4=Direct
    
    // === Printer ===
    printer_mode = 1,            // 1=ESC, 2=ZPL, 3=TSPL, 4=GSv0
    is_color_inversion = false,
    is_open_cash_drawer = false,
    
    // === USB Driver ===
    is_direct_driver = true,     // true=Windows, false=LibUsb
    
    // === USB Direct ===
    printer_vid = 0x04A9,
    printer_pid = 0x2220,
    printer_instance_id = "...",
    
    // === LAN/BT ===
    printer_ip = "192.168.1.100",
    lan_port = 9100,
    
    // === Khác ===
    is_active = true,
    branch_id = Guid.NewGuid(),
    connection_timeout = 5000
};
```

---

## Gỡ Lỗi

### USB không kết nối?

```powershell
# 1. Kiểm tra USB devices
$devices = Get-PnpDevice | Where {$_.FriendlyName -like "*Printer*"}

# 2. Xem details
Get-PnpDeviceProperty -InstanceId $device.InstanceId -KeyName DEVPKEY_Device_InstanceId
```

### LAN không in?

```powershell
# 1. Ping
ping 192.168.1.100

# 2. Kiểm tra port
Test-NetConnection 192.168.1.100 -Port 9100
```

---

## Không Dùng Zadig!

- ❌ **LOẠI BỎ** Zadig approach
- ✅ **DÙNG** Direct Driver (có cài) hoặc USB Direct (không cài)
- ✅ **AN TOÀN** - Không xung đột app cũ

---

## Tài Liệu

- 📖 **PRINTER_HUB_V1.2.md** - Hướng dẫn đầy đủ
- 📋 **CHANGELOG.md** - Lịch sử thay đổi
- 📚 **PRINTER_HUB_GUIDE.md** - Legacy guide (v1.1)

---

**v1.2** | 2026-04-22
