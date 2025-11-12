using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductMicroService.Models;

namespace ProductMicroService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProductController : ControllerBase
    {
        private readonly ProductDbContext _ctx;
        public ProductController(ProductDbContext ctx) => _ctx = ctx;

        [HttpGet]
        public async Task<IActionResult> GetAll() => Ok(await _ctx.Products.ToListAsync());

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var p = await _ctx.Products.FindAsync(id);
            return p == null ? NotFound() : Ok(p);
        }

        [HttpPost]
        public async Task<IActionResult> CreateProduct(Product product)
        {
            // ensure identity not explicitly inserted
            product.Id = 0;
            _ctx.Products.Add(product);
            await _ctx.SaveChangesAsync();
            return CreatedAtAction(nameof(GetById), new { id = product.Id }, product);
        }

        // full update (used by order service to update stock)
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateProduct(int id, Product updated)
        {
            if (id != updated.Id) return BadRequest("ID mismatch");
            var existing = await _ctx.Products.FindAsync(id);
            if (existing == null) return NotFound();
            existing.Name = updated.Name;
            existing.Category = updated.Category;
            existing.Price = updated.Price;
            existing.StockAvailable = updated.StockAvailable;
            await _ctx.SaveChangesAsync();
            return Ok(existing);
        }

        // optional: patch stock only endpoint
        [HttpPatch("{id}/stock")]
        public async Task<IActionResult> PatchStock(int id, [FromBody] StockUpdateDto dto)
        {
            var product = await _ctx.Products.FindAsync(id);
            if (product == null) return NotFound();
            product.StockAvailable = dto.StockAvailable;
            await _ctx.SaveChangesAsync();
            return Ok(product);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var p = await _ctx.Products.FindAsync(id);
            if (p == null) return NotFound();
            _ctx.Products.Remove(p);
            await _ctx.SaveChangesAsync();
            return Ok();
        }
    }

    public class StockUpdateDto { public int StockAvailable { get; set; } }
}
