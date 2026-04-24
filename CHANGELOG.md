# 📝 CHANGELOG - Printer Hub

## v1.2 - PrinterDevice + USB 2 Ways (2026-04-22)

### ✅ Hoàn Thành

#### 1. Chuyển sang PrinterDevice (snake_case)
- **File thay đổi**: `Models/PrinterDevice.cs`
- **Mở rộng fields**:
  - `id` (Guid)
  - `printer_vid`, `printer_pid` (USB)
  - `printer_instance_id` (USB)
  - `printer_ip` (LAN/BT)
  - `lan_port` (LAN, default 9100)
  - `is_color_inversion` (bool)
  - `is_open_cash_drawer` (bool)
  - `is_direct_driver` (bool) - **Chính cái này cho USB**
  - `connection_timeout` (ms)
  - `created_at`, `updated_at`

#### 2. Loại bỏ Zadig Hoàn Toàn
- **File thay đổi**: `ZadigHandler.cs` → DEPRECATED
- **Lý do**: 
  - Xung đột với driver app cũ
  - Không an toàn
  - Phụ thuộc UI automation (dễ hỏng)

#### 3. USB: 2 Cách Kết Nối
- **Cách 1 - Direct Driver** (Windows Printer):
  - Dùng khi: Máy in cài driver sẵn
  - Cấu hình: `is_direct_driver = true` + `printer_name`
  - Ưu điểm: Đơn giản, dùng driver gốc

- **Cách 2 - USB Trực Tiếp** (LibUsbDotNet):
  - Dùng khi: Máy in không cài driver
  - Cấu hình: `is_direct_driver = false` + `printer_vid/pid`
  - Ưu điểm: Không cần Zadig, không xung đột

#### 4. Update PrinterHelper
- **File thay đổi**: `Utilities/PrinterHelper.cs`
  - `SendToPrinterUSB()` - Accept `PrinterDevice`, hỗ trợ 2 ways
  - `SendToPrinterLAN()` - Accept `PrinterDevice`
  - `SendToPrinterBluetooth()` - Accept `PrinterDevice`
  - Thêm comments chi tiết cho mỗi method

#### 5. Tạo DirectPrinterManager
- **File mới**: `Utilities/DirectPrinterManager.cs`
- **Tình trạng**: DRAFT (chờ thoả thuận về loại POS)
- **Hỗ trợ 3 cách kết nối POS**:
  1. Serial Port (COM1, COM2, etc)
  2. TCP/IP Internal
  3. API HTTP

#### 6. Documentation
- **File mới**: `PRINTER_HUB_V1.2.md` - Hướng dẫn chi tiết
  - USB: 2 cách kết nối + code ví dụ
  - LAN/BT: Cấu hình + gỡ lỗi
  - So sánh Direct Driver vs LibUsbDotNet
  - Code ví dụ hoàn chỉnh

### ❌ Xóa
- `Models/Printer.cs` - Không dùng (dùng PrinterDevice thay thế)

### ⚠️ DEPRECATED
- `ZadigHandler.cs` - Chỉ chứa thông báo deprecate
- Giữ để reference, có thể xóa sau

---

## v1.1 - USB Trực Tiếp (2026-04-22)

### ✅ Hoàn Thành
- Tạo `Printer` class (giải quyết lỗi compilation)
- Tạo `UsbPrinterManager` - Quét USB devices
- Loại bỏ Zadig (tạo guide thay thế)
- Update `PRINTER_HUB_GUIDE.md`

### ❌ Vấn Đề
- `Printer` class sử dụng PascalCase (khác API)
- Redundant với `PrinterDevice` đã có sẵn

---

## v1.0 - Initial (Trước 2026-04-22)

### ✅ Có Sẵn
- ✅ LAN connection
- ✅ Bluetooth connection
- ✅ USB connection (via Zadig - **có vấn đề**)
- ✅ PrinterDevice model
- ✅ PrinterHelper with ESC/POS, ZPL, TSPL support

### ❌ Vấn Đề
- ❌ Zadig gây xung đột với driver app cũ
- ❌ Printer class không xác định (dùng object thông thường)
- ❌ Không hỗ trợ Direct/POS
- ⚠️ Cần document chi tiết

---

## 🎯 Roadmap

### Tiếp Theo (Priority 1)
- [ ] Triển khai Direct/POS connection
  - Xác định loại POS (Serial/TCP/API)
  - Implement `SendViaSerialPort()` / `SendViaTCP()` / `SendViaAPI()`
  - Ghi tests

### Tiếp Theo (Priority 2)
- [ ] Tạo API endpoints
  - GET `/api/printer` - Liệt kê máy in
  - POST `/api/printer` - Tạo máy in
  - PUT `/api/printer/{id}` - Cập nhật
  - DELETE `/api/printer/{id}` - Xóa
  - POST `/api/printer/{id}/print` - In

### Tiếp Theo (Priority 3)
- [ ] UI quản lý máy in (MVVM, WPF)
- [ ] Unit tests cho các methods
- [ ] Integration tests
- [ ] Performance testing

---

## 📊 Thống Kê Code

```
Models/
  ├── PrinterDevice.cs       (170 lines, snake_case)  ✅
  ├── PrinterMode.cs
  └── PrintCommand.cs

Utilities/
  ├── PrinterHelper.cs       (1500+ lines)
  │   ├── SendToPrinterUSB   (USB: 2 ways)
  │   ├── SendToPrinterLAN   (LAN connection)
  │   └── SendToPrinterBluetooth (BT connection)
  └── DirectPrinterManager.cs (Draft)

Core/
  ├── ZadigHandler.cs        (Deprecated)
  └── UsbPrinterManager.cs    (Helper methods)

Docs/
  ├── PRINTER_HUB_V1.2.md     (Complete guide)
  ├── PRINTER_HUB_GUIDE.md    (Legacy)
  └── CHANGELOG.md            (This file)
```

---

## 🔍 So Sánh Phiên Bản

| Tính năng | v1.0 | v1.1 | v1.2 |
|----------|------|------|------|
| **LAN** | ✅ | ✅ | ✅ |
| **Bluetooth** | ✅ | ✅ | ✅ |
| **USB Direct Driver** | ❌ | ❌ | ✅ |
| **USB LibUsbDotNet** | ❌ | ⚠️ Zadig | ✅ |
| **USB (Zadig)** | ⚠️ Có vấn đề | ⚠️ Deprecated | ❌ |
| **Direct/POS** | ❌ | ❌ | 🚧 Draft |
| **PrinterDevice** | ✅ | ✅ | ✅✨ |
| **Documentation** | ❌ | ✅ | ✅✨ |

---

## 💡 Ghi Chú Quan Trọng

### USB Connection
- **KHÔNG cần Zadig** - Xóa ngay!
- **2 cách**: Direct Driver (dễ) + LibUsbDotNet (mạnh)
- **VID/PID** - Từ Device Manager, không phải Zadig

### PrinterDevice
- **Snake_case** - Phù hợp API
- **Mở rộng** - Thêm 6 fields mới
- **Backward compatible** - Fields cũ vẫn dùng được

### Loại Bỏ
- ❌ Printer.cs (PascalCase, redundant)
- ❌ Zadig workflow (xung đột, không an toàn)
- ✅ Giữ ZadigHandler.cs (để reference)

---

**Last Updated**: 2026-04-22  
**Maintained By**: Development Team
