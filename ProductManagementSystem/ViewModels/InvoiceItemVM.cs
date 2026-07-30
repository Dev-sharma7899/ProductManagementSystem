using ProductManagementSystem.ViewModels;

namespace ProductManagementSystem.ViewModels
{
    public class InvoiceItemVM
    {
        public int ProductId { get; set; }

        public int Quantity { get; set; }

        public decimal UnitPrice { get; set; }

        public decimal Amount { get; set; }
    }
}

