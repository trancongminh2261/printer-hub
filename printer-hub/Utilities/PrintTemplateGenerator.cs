using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using MonaPrinterHub.Models;

namespace printer.Utilities
{
    /// <summary>
    /// Generate print templates từ OrderInvoiceDataDto
    /// Hỗ trợ: Hóa đơn (Bill), Tem (Label), Phiếu bếp (KitchenReceipt)
    /// </summary>
    public static class PrintTemplateGenerator
    {
        private const int RECEIPT_WIDTH = 80; // mm

        /// <summary>
        /// Generate Bill template (hóa đơn)
        /// </summary>
        public static List<string> GenerateBillTemplate(OrderInvoiceDataDto data)
        {
            var lines = new List<string>();

            try
            {
                // Header - Branch Info
                lines.Add(CenterText(data.branch?.name ?? "RESTAURANT", RECEIPT_WIDTH));
                lines.Add(CenterText("---", RECEIPT_WIDTH));
                lines.Add(data.branch?.address ?? "");
                lines.Add($"Tel: {data.branch?.phone ?? ""}");
                lines.Add("".PadRight(RECEIPT_WIDTH, '-'));
                lines.Add("");

                // Order Info
                lines.Add($"Hoá đơn: {data.order?.code ?? "N/A"}");
                lines.Add($"Ngày: {UnixTimestampToDateTime(data.order?.created ?? 0):dd/MM/yyyy HH:mm}");
                lines.Add($"Bàn: {data.table?.name ?? "N/A"}");
                if (!string.IsNullOrEmpty(data.customer?.name))
                    lines.Add($"Khách: {data.customer?.name}");
                lines.Add("");

                // Details Header
                lines.Add("Sản phẩm".PadRight(45) + "SL".PadRight(8) + "Giá".PadRight(27));
                lines.Add("".PadRight(RECEIPT_WIDTH, '-'));

                // Order Details
                foreach (var detail in data.order_details ?? new List<OrderDetailInvoiceDto>())
                {
                    var dishName = detail.dish_name ?? "N/A";
                    var quantity = detail.quantity ?? 0;
                    var totalPrice = detail.total_price ?? 0;

                    // Tên món (có thể wrap)
                    lines.Add(WrapText(dishName, 45) + quantity.ToString().PadRight(8) + FormatPrice(totalPrice));

                    // Toppings
                    if (detail.toppings?.Count > 0)
                    {
                        foreach (var topping in detail.toppings)
                        {
                            var toppingLine = $"  + {topping.name} x{topping.quantity}";
                            lines.Add(WrapText(toppingLine, 45) + "".PadRight(8) + FormatPrice(topping.price * topping.quantity));
                        }
                    }
                }

                lines.Add("".PadRight(RECEIPT_WIDTH, '-'));

                // Summary
                lines.Add("Tổng tiền".PadRight(45) + FormatPrice(data.order?.total_price ?? 0).PadLeft(35));
                if (data.order?.total_promotion_discount > 0)
                    lines.Add("Giảm giá".PadRight(45) + FormatPrice(-(data.order?.total_promotion_discount ?? 0)).PadLeft(35));
                if (data.order?.vat_price > 0)
                    lines.Add("VAT".PadRight(45) + FormatPrice(data.order?.vat_price ?? 0).PadLeft(35));
                if (data.order?.delivery_fee > 0)
                    lines.Add("Phí giao".PadRight(45) + FormatPrice(data.order?.delivery_fee ?? 0).PadLeft(35));

                lines.Add("".PadRight(RECEIPT_WIDTH, '-'));
                lines.Add(CenterText($"Cần trả: {FormatPrice(data.order?.total_price_due ?? 0)}", RECEIPT_WIDTH));
                lines.Add(CenterText($"Đã thanh toán: {FormatPrice(data.order?.paid ?? 0)}", RECEIPT_WIDTH));

                if (data.order?.note != null)
                {
                    lines.Add("");
                    lines.Add("Ghi chú: " + WrapText(data.order.note, 72));
                }

                lines.Add("");
                lines.Add(CenterText(DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss"), RECEIPT_WIDTH));
                lines.Add(CenterText("Cảm ơn quý khách!", RECEIPT_WIDTH));
            }
            catch (Exception ex)
            {
                lines.Add($"Error generating bill: {ex.Message}");
            }

            return lines;
        }

        /// <summary>
        /// Generate Label template (tem)
        /// </summary>
        public static List<string> GenerateLabelTemplate(OrderInvoiceDataDto data, OrderDetailInvoiceDto detail)
        {
            var lines = new List<string>();

            try
            {
                lines.Add(CenterText("=== TEM NHÃN ===", RECEIPT_WIDTH));
                lines.Add("");
                lines.Add(CenterText(data.order?.code ?? "N/A", RECEIPT_WIDTH));
                lines.Add(CenterText($"Bàn: {data.table?.name}", RECEIPT_WIDTH));
                lines.Add("");

                // Dish info
                lines.Add(WrapText($"Món: {detail?.dish_name ?? "N/A"}", RECEIPT_WIDTH));
                lines.Add(WrapText($"SL: {detail?.quantity ?? 0}", RECEIPT_WIDTH));

                // Toppings
                if (detail?.toppings?.Count > 0)
                {
                    lines.Add("");
                    lines.Add("Thêm:");
                    foreach (var topping in detail.toppings)
                    {
                        lines.Add(WrapText($"- {topping.name} x{topping.quantity}", RECEIPT_WIDTH));
                    }
                }

                lines.Add("");
                lines.Add(CenterText(DateTime.Now.ToString("HH:mm"), RECEIPT_WIDTH));
            }
            catch (Exception ex)
            {
                lines.Add($"Error generating label: {ex.Message}");
            }

            return lines;
        }

        /// <summary>
        /// Generate Kitchen Receipt template (phiếu bếp)
        /// </summary>
        public static List<string> GenerateKitchenReceiptTemplate(OrderInvoiceDataDto data)
        {
            var lines = new List<string>();

            try
            {
                lines.Add(CenterText("=== PHIẾU BẾP ===", RECEIPT_WIDTH));
                lines.Add("");
                lines.Add(CenterText(data.order?.code ?? "N/A", RECEIPT_WIDTH));
                lines.Add(CenterText($"Bàn: {data.table?.name}", RECEIPT_WIDTH));
                lines.Add(CenterText($"Khách: {data.customer?.name ?? "N/A"}", RECEIPT_WIDTH));
                lines.Add("");

                lines.Add("DANH SÁCH ĐỒNG:");
                lines.Add("".PadRight(RECEIPT_WIDTH, '-'));

                foreach (var detail in data.order_details ?? new List<OrderDetailInvoiceDto>())
                {
                    lines.Add(WrapText($"{detail.quantity}x {detail.dish_name}", RECEIPT_WIDTH));

                    if (detail.toppings?.Count > 0)
                    {
                        foreach (var topping in detail.toppings)
                        {
                            lines.Add(WrapText($"    + {topping.name} x{topping.quantity}", RECEIPT_WIDTH));
                        }
                    }
                }

                if (!string.IsNullOrEmpty(data.order?.note))
                {
                    lines.Add("");
                    lines.Add("GHI CHÚ:");
                    lines.Add(WrapText(data.order.note, RECEIPT_WIDTH));
                }

                lines.Add("");
                lines.Add(CenterText(DateTime.Now.ToString("dd/MM/yyyy HH:mm"), RECEIPT_WIDTH));
            }
            catch (Exception ex)
            {
                lines.Add($"Error generating kitchen receipt: {ex.Message}");
            }

            return lines;
        }

        // ===== HELPER METHODS =====

        private static string CenterText(string text, int width)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var padding = (width - text.Length) / 2;
            return text.PadLeft(text.Length + padding).PadRight(width);
        }

        private static string WrapText(string text, int width)
        {
            if (string.IsNullOrEmpty(text) || text.Length <= width)
                return text;

            var sb = new StringBuilder();
            for (int i = 0; i < text.Length; i += width)
            {
                if (i + width < text.Length)
                    sb.AppendLine(text.Substring(i, width));
                else
                    sb.Append(text.Substring(i));
            }
            return sb.ToString().TrimEnd();
        }

        private static string FormatPrice(double? price)
        {
            return (price ?? 0).ToString("N0") + "đ";
        }

        private static DateTime UnixTimestampToDateTime(double timestamp)
        {
            var dateTime = new DateTime(1970, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc);
            dateTime = dateTime.AddSeconds(timestamp).ToLocalTime();
            return dateTime;
        }
    }
}
