using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EmployeeCrud.Models
{
    [Index(nameof(EmployeeCode), IsUnique = true)]
    public class Employee
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Please enter Employee Code.")]
        public string? EmployeeCode { get; set; }

        [Required(ErrorMessage = "Please enter First Name.")]
        public string FirstName { get; set; }

        [Required(ErrorMessage = "Please enter Last Name.")]
        public string LastName { get; set; }

        [Required(ErrorMessage = "Please enter Email.")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Please enter Phone Number.")]
        public string Phone { get; set; }

        [Required(ErrorMessage = "Please select Joining Date.")]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        [DataType(DataType.Date)]
        public DateTime? JoiningDate { get; set; }

        [Required(ErrorMessage = "Please enter Salary.")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal? Salary { get; set; }

        [Required(ErrorMessage = "Please select Department.")]
        public int? DepartmentId { get; set; }
        public bool IsActive { get; set; }

        public string? DepartmentName { get; set; }
        public DateTimeOffset? Created_On { get; set; }
    }
}


