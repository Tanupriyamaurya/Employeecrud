using Microsoft.EntityFrameworkCore;
using EmployeeCrud.Models;  

namespace EmployeeCrud.Controllers.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {

        }
        public DbSet<Employee> Employee { get; set; }
        public DbSet<Department> Department { get; set; }
        public DbSet<ProfileUpload> ProfileUploads { get; set; }
        public DbSet<Department> Departments { get; set; }
    }
}
