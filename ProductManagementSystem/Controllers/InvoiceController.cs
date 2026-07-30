using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ProductManagementSystem.Models;
using ProductManagementSystem.ViewModels;

namespace ProductManagementSystem.Controllers
{
    public class InvoiceController : Controller
    {
        private readonly ProdDbContext _context;
        private IWebHostEnvironment environment;

        public InvoiceController(ProdDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            this.environment = environment;
        }

        public IActionResult Create()
        {
            InvoiceVM vm = new InvoiceVM();

            vm.Products = _context.Products
                .Select(x => new SelectListItem
                {
                    Value = x.ProductId.ToString(),
                    Text = x.Name
                }).ToList();

            vm.Items.Add(new InvoiceItemVM());

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(InvoiceVM vm)
        {
            // Drop empty/incomplete rows (e.g. a blank row left over from the UI)
            vm.Items = vm.Items?.Where(x => x.ProductId > 0 && x.Quantity > 0).ToList()
                       ?? new List<InvoiceItemVM>();

            if (vm.Items.Count == 0)
            {
                ModelState.AddModelError("", "Please add at least one item with quantity.");
            }

            // Load the real products from DB - never trust price/stock sent from the browser
            var productIds = vm.Items.Select(x => x.ProductId).Distinct().ToList();
            var products = _context.Products
                .Where(x => productIds.Contains(x.ProductId))
                .ToList();

            foreach (var item in vm.Items)
            {
                var product = products.FirstOrDefault(x => x.ProductId == item.ProductId);

                if (product == null)
                {
                    ModelState.AddModelError("", "One of the selected products is invalid.");
                    continue;
                }

                if (item.Quantity > product.Stock)
                {
                    ModelState.AddModelError("",
                        $"Insufficient stock for '{product.Name}'. Available: {product.Stock}, Requested: {item.Quantity}");
                }

                // Recalculate price/amount from DB values (ignore whatever the client sent)
                item.UnitPrice = product.UnitPrice;
                item.Amount = product.UnitPrice * item.Quantity;
            }

            if (!ModelState.IsValid)
            {
                vm.Products = _context.Products
                    .Select(x => new SelectListItem { Value = x.ProductId.ToString(), Text = x.Name })
                    .ToList();

                if (vm.Items.Count == 0)
                    vm.Items.Add(new InvoiceItemVM());

                return View(vm);
            }

            decimal subTotal = vm.Items.Sum(x => x.Amount);
            decimal gst = Math.Round(subTotal * 0.18m, 2);
            decimal grandTotal = subTotal + gst;

            using var transaction = _context.Database.BeginTransaction();
            try
            {
                var invoice = new Invoice
                {
                    InvoiceNo = "INV-" + DateTime.Now.ToString("yyyyMMddHHmmss"),
                    CustomerName = vm.CustomerName,
                    InvoiceDate = DateTime.Now,
                    SubTotal = subTotal,
                    GST = gst,
                    GrandTotal = grandTotal
                };

                _context.Invoices.Add(invoice);
                _context.SaveChanges(); // generates InvoiceId

                foreach (var item in vm.Items)
                {
                    _context.InvoiceItems.Add(new InvoiceItem
                    {
                        InvoiceId = invoice.InvoiceId,
                        ProductId = item.ProductId,
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice,
                        Amount = item.Amount
                    });

                    // Reduce stock
                    var product = products.First(x => x.ProductId == item.ProductId);
                    product.Stock -= item.Quantity;
                }

                _context.SaveChanges();
                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                ModelState.AddModelError("", "Something went wrong while saving the invoice. Please try again.");

                vm.Products = _context.Products
                    .Select(x => new SelectListItem { Value = x.ProductId.ToString(), Text = x.Name })
                    .ToList();

                return View(vm);
            }

            TempData["Success"] = "Invoice saved successfully!";
            return RedirectToAction("Create");
        }

        // Now returns both price AND current stock, so the UI can block over-selling client-side too
        public JsonResult GetPrice(int id)
        {
            var product = _context.Products.FirstOrDefault(x => x.ProductId == id);

            if (product == null)
                return Json(new { price = 0, stock = 0 });

            return Json(new { price = product.UnitPrice, stock = product.Stock });
        }




        public IActionResult Index()
        {
            var invoices = _context.Invoices
                .OrderByDescending(x => x.InvoiceId)
                .ToList();
            return View(invoices);
        }

        public IActionResult Details(int id)
        {
            var invoice = _context.Invoices
                .Include(x => x.InvoiceItems)
                .ThenInclude(x => x.Product)
                .FirstOrDefault(x => x.InvoiceId == id);

            if (invoice == null) return NotFound();
            return View(invoice);
        }



    }
}