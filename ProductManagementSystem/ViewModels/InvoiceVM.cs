using Microsoft.AspNetCore.Mvc.Rendering;
using ProductManagementSystem.Models;

namespace ProductManagementSystem.ViewModels
{
    public class InvoiceVM
    {
        public string CustomerName { get; set; }

        public DateTime InvoiceDate { get; set; } = DateTime.Now;

        public List<InvoiceItemVM> Items { get; set; } = new();

        public decimal SubTotal { get; set; }

        public decimal GST { get; set; }

        public decimal GrandTotal { get; set; }

        public List<SelectListItem>? Products { get; set; }
    }
}
