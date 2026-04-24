using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MonaPrinterHub.Models
{
    /// <summary>
    /// DTO chứa tất cả dữ liệu cần thiết để render invoice trên client
    /// </summary>
    public class OrderInvoiceDataDto
    {
        public OrderInvoiceDto order { get; set; }
        public BranchInvoiceDto branch { get; set; }
        public TableInvoiceDto table { get; set; }
        public CustomerInvoiceDto customer { get; set; }
        public List<OrderDetailInvoiceDto> order_details { get; set; }
    }

    public class OrderInvoiceDto
    {
        public int id { get; set; }
        public string code { get; set; }
        public double? total_price { get; set; }
        public double? paid { get; set; }
        public double? total_price_due { get; set; }
        public double? vat_price { get; set; }
        public double? delivery_fee { get; set; }
        public double? total_promotion_discount { get; set; }
        public string note { get; set; }
        public double? created { get; set; } // Unix timestamp
        public double? completed_date { get; set; } // Unix timestamp
        public int? total_customer { get; set; }
    }

    public class BranchInvoiceDto
    {
        public int id { get; set; }
        public string name { get; set; }
        public string phone { get; set; }
        public string address { get; set; }
    }

    public class TableInvoiceDto
    {
        public int id { get; set; }
        public string name { get; set; }
    }

    public class CustomerInvoiceDto
    {
        public int id { get; set; }
        public string name { get; set; }
        public string phone { get; set; }
    }

    public class OrderDetailInvoiceDto
    {
        public int id { get; set; }
        public int? dish_id { get; set; }
        public string dish_name { get; set; }
        public int? quantity { get; set; }
        public double? price { get; set; } // Giá đơn vị
        public double? total_price { get; set; }
        public double? total_topping_price { get; set; }
        public double? total_vat_price { get; set; }
        public double? promotion_discount_amount { get; set; }
        public List<ToppingInvoiceDto> toppings { get; set; }
    }

    public class ToppingInvoiceDto
    {
        public int id { get; set; }
        public string name { get; set; }
        public double? price { get; set; }
        public int? quantity { get; set; }
    }
}
