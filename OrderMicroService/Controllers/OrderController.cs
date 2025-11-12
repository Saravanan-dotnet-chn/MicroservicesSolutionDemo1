using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderMicroService;
using OrderMicroService.Models;
using System.Net.Http.Json;

namespace OrderMicroService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class OrderController : ControllerBase
    {
        private readonly OrderDbContext _repo;
        private readonly HttpClient _client;

        public OrderController(OrderDbContext orderDbContext, IHttpClientFactory httpClientFactory)
        {
            _repo = orderDbContext;
            _client = httpClientFactory.CreateClient();
        }

        // ✅ Create Order
        [HttpPost]
        public async Task<IActionResult> CreateOrder(int productId, int quantity)
        {
            var product = await _client.GetFromJsonAsync<ProductDto>(
                $"http://localhost:5074/api/Product/{productId}"
            );

            if (product == null)
                return NotFound("Product not available");

            if (product.StockAvailable == 0)
                return BadRequest("Product is Out of stock…!!!");

            if (quantity > product.StockAvailable)
                return BadRequest("The given quantity for the given product is not available…!!");

            // Deduct stock in Product Service
            product.StockAvailable -= quantity;
            await _client.PutAsJsonAsync($"http://localhost:5074/api/Product/{productId}", product);

            var total = product.Price * quantity;

            var order = new Orders
            {
                ProductId = productId,
                Quantity = quantity,
                TotalAmount = (decimal)total
            };

            _repo.Orders.Add(order);
            await _repo.SaveChangesAsync();

            return CreatedAtAction(nameof(GetOrderById), new { id = order.Id }, order);
        }

        // ✅ Get All Orders
        [HttpGet]
        public async Task<IActionResult> GetAllOrders()
        {
            var orders = await _repo.Orders.ToListAsync();
            return Ok(orders);
        }

        // ✅ Get Order by ID
        [HttpGet("{id}")]
        public async Task<IActionResult> GetOrderById(int id)
        {
            var order = await _repo.Orders.FindAsync(id);
            if (order == null)
                return NotFound("Order not found");

            return Ok(order);
        }

        // ✅ Update Order (Adjusts Product Stock Automatically)
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateOrder(int id, int newQuantity)
        {
            var order = await _repo.Orders.FindAsync(id);
            if (order == null)
                return NotFound("Order not found");

            var product = await _client.GetFromJsonAsync<ProductDto>(
                $"http://localhost:5074/api/Product/{order.ProductId}"
            );

            if (product == null)
                return NotFound("Product not found");

            int diff = newQuantity - order.Quantity;

            if (diff > 0)
            {
                // Trying to increase order quantity
                if (diff > product.StockAvailable)
                    return BadRequest("Not enough stock to increase quantity.");
                product.StockAvailable -= diff;
            }
            else if (diff < 0)
            {
                // Reduced quantity — return stock
                product.StockAvailable += Math.Abs(diff);
            }

            await _client.PutAsJsonAsync($"http://localhost:5074/api/Product/{product.Id}", product);

            order.Quantity = newQuantity;
            order.TotalAmount = (decimal)(product.Price * newQuantity);

            _repo.Entry(order).State = EntityState.Modified;
            await _repo.SaveChangesAsync();

            return Ok(order);
        }

        // ✅ Delete Order (Restores Product Stock)
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteOrder(int id)
        {
            var order = await _repo.Orders.FindAsync(id);
            if (order == null)
                return NotFound("Order not found");

            var product = await _client.GetFromJsonAsync<ProductDto>(
                $"http://localhost:5074/api/Product/{order.ProductId}"
            );

            if (product != null)
            {
                // Restore stock when order is deleted
                product.StockAvailable += order.Quantity;
                await _client.PutAsJsonAsync($"http://localhost:5074/api/Product/{product.Id}", product);
            }

            _repo.Orders.Remove(order);
            await _repo.SaveChangesAsync();

            return Ok("Order deleted and stock restored.");
        }
    }

    // ✅ Product DTO
    public class ProductDto
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public double Price { get; set; }
        public int StockAvailable { get; set; }
    }
}
