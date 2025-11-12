using Microsoft.EntityFrameworkCore;
using OrderMicroService.Models;

namespace OrderMicroService
{
    public class OrderDbContext : DbContext
    {
        public OrderDbContext(DbContextOptions<OrderDbContext> options) : base(options) { }
        public DbSet<Orders> Orders { get; set; }
    }
}
