using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EmployeeCrud.Models;
using EmployeeCrud.Controllers.Data;

public class EmployeesController : Controller
{
    private readonly ApplicationDbContext _context;

    public EmployeesController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: EMPLOYEES
    public async Task<IActionResult> Index(string searchString, int? departmentId, int page = 1)
    {
        int pageSize = 5;

        // ✅ FIX: always load departments safely
        ViewBag.Departments = _context.Department?.ToList() ?? new List<Department>();
        var employees = (await _context.Employee
       .FromSqlRaw("EXEC GetEmployees")
       .AsNoTracking()
       .ToListAsync())
       .OrderByDescending(e => e.Created_On)
       .ToList();
        // SEARCH FILTER
        if (!string.IsNullOrEmpty(searchString))
        {
            employees = employees.Where(e =>
                (!string.IsNullOrEmpty(e.FirstName) && e.FirstName.Contains(searchString)) ||
                (!string.IsNullOrEmpty(e.LastName) && e.LastName.Contains(searchString)) ||
                (!string.IsNullOrEmpty(e.EmployeeCode) && e.EmployeeCode.Contains(searchString))
            ).ToList();
        }

        // DEPARTMENT FILTER
        if (departmentId.HasValue)
        {
            employees = employees.Where(e => e.DepartmentId == departmentId.Value).ToList();
        }

        int totalRecords = employees.Count;

        var pagedEmployees = employees
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = (int)Math.Ceiling(totalRecords / (double)pageSize);
        ViewBag.StartRecord = totalRecords == 0 ? 0 : ((page - 1) * pageSize) + 1;
        ViewBag.EndRecord = Math.Min(page * pageSize, totalRecords);
        ViewBag.TotalRecords = totalRecords;

        return View(pagedEmployees);
    }
    // GET: EMPLOYEES/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
            return NotFound();

        var employee = (await _context.Employee
            .FromSqlRaw("EXEC GetEmployeeById {0}", id)
            .AsNoTracking()
            .ToListAsync())
            .FirstOrDefault();

        if (employee == null)
            return NotFound();

        return View(employee);
    }

    // GET: EMPLOYEES/Create
    public IActionResult Create()
    {
        ViewBag.Departments = _context.Department.ToList();
        return View();
    }

    // POST: EMPLOYEES/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Employee employee)
    {
        if (!ModelState.IsValid)
        {
            foreach (var item in ModelState)
            {
                foreach (var error in item.Value.Errors)
                {
                    System.Diagnostics.Debug.WriteLine(
                        $"{item.Key} => {error.ErrorMessage}");
                }
            }

            ViewBag.Departments = _context.Department.ToList();
            return View(employee);
        }

        // Duplicate check
        bool exists = await _context.Employee
            .AnyAsync(e => e.EmployeeCode == employee.EmployeeCode);

        if (exists)
        {
            ModelState.AddModelError("", "Employee Code already exists.");
            ViewBag.Departments = _context.Department.ToList();
            return View(employee);
        }

        await _context.Database.ExecuteSqlRawAsync(
     "EXEC InsertOrUpdate @p0,@p1,@p2,@p3,@p4,@p5,@p6,@p7,@p8",
     employee.EmployeeCode,
     employee.FirstName,
     employee.LastName,
     employee.Email,
     employee.Phone,
     employee.JoiningDate,
     employee.Salary,
     employee.IsActive,
     employee.DepartmentId
 );
        TempData["SuccessMessage"] = "Employee added successfully.";
        return RedirectToAction(nameof(Index));
    }

    // GET: EMPLOYEES/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
            return NotFound();

        var employee = (await _context.Employee
            .FromSqlRaw("EXEC GetEmployeeById {0}", id)
            .AsNoTracking()
            .ToListAsync())
            .FirstOrDefault();

        if (employee == null)
            return NotFound();

        ViewBag.Departments = _context.Department.ToList();
        return View(employee);
    }

    // POST: EMPLOYEES/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Employee employee)
    {
        if (id != employee.Id)
            return NotFound();

        if (!ModelState.IsValid)
        {
            ViewBag.Departments = _context.Department.ToList();
            return View(employee);
        }

        await _context.Database.ExecuteSqlRawAsync(
            "EXEC UpdateEmployee @p0,@p1,@p2,@p3,@p4,@p5,@p6,@p7,@p8,@p9",
            employee.Id,
            employee.EmployeeCode,
            employee.FirstName,
            employee.LastName,
            employee.Email,
            employee.Phone,
            employee.JoiningDate,
            employee.Salary,
            employee.IsActive,
            employee.DepartmentId
        );

        TempData["SuccessMessage"] = "Employee updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    // GET: EMPLOYEES/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
            return NotFound();

        var employee = (await _context.Employee
            .FromSqlRaw("EXEC GetEmployeeById {0}", id)
            .AsNoTracking()
            .ToListAsync())
            .FirstOrDefault();

        if (employee == null)
            return NotFound();

        return View(employee);
    }

    // POST: EMPLOYEES/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await _context.Database.ExecuteSqlRawAsync(
            "EXEC DeleteEmployee @p0",
            id
        );

        TempData["SuccessMessage"] = "Employee deleted successfully.";
        return RedirectToAction(nameof(Index));
    }

    private bool EmployeeExists(int id)
    {
        return _context.Employee.Any(e => e.Id == id);
    }
}