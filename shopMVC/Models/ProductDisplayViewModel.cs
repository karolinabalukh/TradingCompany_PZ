namespace shopMVC.Models
{
    public class ProductDisplayViewModel
    {
        public int ProductId { get; set; }

        public string ProductName { get; set; } = string.Empty;

        public decimal Price { get; set; }

        public int QuantityInStock { get; set; }
    }
}