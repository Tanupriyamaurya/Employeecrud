using ClosedXML.Excel;
using DocumentFormat.OpenXml.Bibliography;
using EmployeeCrud.Controllers.Data;
using EmployeeCrud.Models;
using EmployeeCrud.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace EmployeeCrud.Controllers
{
    public class ProfileUploadController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ProfileUploadController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var uploads = _context.ProfileUploads
                         .OrderByDescending(x => x.UploadedDate)
                         .ToList();

            return View(uploads);

        }

        public IActionResult Upload(int page = 1)
        {
            int pageSize = 5;
            int totalRecords = _context.ProfileUploads.Count();
            var uploads = _context.ProfileUploads
                            .OrderByDescending(x => x.UploadedDate)
                            .Skip((page - 1) * pageSize)
                            .Take(pageSize)
                            .ToList();

            ViewBag.Uploads = uploads;

            ViewBag.CurrentPage = page;

            ViewBag.TotalPages = (int)Math.Ceiling(
                _context.ProfileUploads.Count() / (double)pageSize);

            ViewBag.StartRecord = totalRecords == 0 ? 0 : ((page - 1) * pageSize) + 1;
            ViewBag.EndRecord = Math.Min(page * pageSize, totalRecords);
            ViewBag.TotalRecords = totalRecords;

            return View();
        }
        [HttpPost]
        public async Task<IActionResult> Upload(UploadFileViewModel model)
        {
            if (model.File == null || model.File.Length == 0)
            {
                TempData["ErrorMessage"] = "Please select a file";
                return View(model);
            }

            var extension = Path.GetExtension(model.File.FileName).ToLower();

            if (extension != ".csv" && extension != ".xlsx")
            {
                TempData["ErrorMessage"] = "Only CSV and Excel files are allowed.";
                return RedirectToAction("Upload");
            }
            // Upload folder path
            var uploadPath = Path.Combine(
            Directory.GetCurrentDirectory(),
            "wwwroot",
            "Uploads");

            // Create folder if it doesn't exist
            if (!Directory.Exists(uploadPath))
            {
                Directory.CreateDirectory(uploadPath);
            }

            var filePath = Path.Combine(
                uploadPath,
                model.File.FileName);

            // Save file
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await model.File.CopyToAsync(stream);
            }
            if (extension == ".xlsx")
            {
                using var workbook = new XLWorkbook(filePath);

                if (workbook.Worksheets.Count == 0)
                {
                    TempData["ErrorMessage"] = "Excel file has no worksheets.";
                    return RedirectToAction("Upload");
                }

                var worksheet = workbook.Worksheets.First();

                var csvPath = Path.ChangeExtension(filePath, ".csv");

                using (var writer = new StreamWriter(csvPath))
                {
                    foreach (var row in worksheet.RowsUsed())
                    {
                        var values = row.Cells()
                                        .Select(c => c.GetValue<string>());

                        writer.WriteLine(string.Join(",", values));
                    }
                }

                filePath = csvPath;
            }
            string savedFileName = Path.GetFileName(filePath);

            // Count records (excluding header row)
            int totalRecords = 0;

            _context.Database.ExecuteSqlRaw(
     "EXEC InsertProfileUpload {0},{1},{2},{3},{4},{5}",
     model.DataProfile,
     savedFileName,     
     model.File.Length,
     totalRecords,
     "Pending",
     false
 );
            TempData["SuccessMessage"] = "File uploaded successfully.";
            return RedirectToAction("Upload");
        }
        public IActionResult Download(string fileName)
        {
            var path = Path.Combine(
                Directory.GetCurrentDirectory(),
                "wwwroot/Uploads",
                fileName);

            byte[] bytes =
                System.IO.File.ReadAllBytes(path);

            return File(
                bytes,
                "text/csv",
                fileName);
        }

        [HttpPost]
        public async Task<IActionResult> SaveData(int uploadId)
        {
            var upload = await _context.ProfileUploads
                .FirstOrDefaultAsync(x => x.Id == uploadId);

            if (upload == null)
                return NotFound();

            if (upload.IsSaved)
            {
                TempData["ErrorMessage"] = "Data already saved.";
                return RedirectToAction("Upload");
            }

            var filePath = Path.Combine(
                Directory.GetCurrentDirectory(),
                "wwwroot",
                "Uploads",
                upload.FileName);

            if (!System.IO.File.Exists(filePath))
            {
                TempData["ErrorMessage"] = "File not found.";
                return RedirectToAction("Upload");
            }

            // ==============================
            // STEP 1: Convert Excel → CSV
            // ==============================
            var extension = Path.GetExtension(filePath).ToLower();

            if (extension == ".xlsx")
            {
                using var workbook = new XLWorkbook(filePath);

                if (workbook.Worksheets.Count == 0)
                {
                    TempData["ErrorMessage"] = "Excel file has no worksheets.";
                    return RedirectToAction("Upload");
                }

                var ws = workbook.Worksheet(1);
                var csvPath = Path.ChangeExtension(filePath, ".csv");

                using var writer = new StreamWriter(csvPath);

                foreach (var row in ws.RowsUsed())
                {
                    var values = row.Cells()
                        .Select(c => c.GetString().Replace(",", " "));

                    writer.WriteLine(string.Join(",", values));
                }

                filePath = csvPath; // switch to CSV
            }

            // ==============================
            // STEP 2: Read CSV file
            // ==============================
            var lines = System.IO.File.ReadAllLines(filePath);

            if (lines.Length <= 1)
            {
                TempData["ErrorMessage"] = "No data found in file.";
                return RedirectToAction("Upload");
            }

            var employees = new List<Employee>();

            foreach (var line in lines.Skip(1))
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                var data = line.Split(',');

                // Must have 9 columns
                if (data.Length < 9)
                {
                    TempData["ErrorMessage"] =
                        $"Invalid format. Expected 9 columns but found {data.Length}.";
                    return RedirectToAction("Upload");
                }

                // Employee Code (REQUIRED)
                var employeeCode = data[0]?.Trim();

                if (string.IsNullOrWhiteSpace(employeeCode))
                {
                    TempData["ErrorMessage"] = "EmployeeCode cannot be empty.";
                    return RedirectToAction("Upload");
                }

                // Department
                var deptName = data[8]?.Trim();

                var dept = await _context.Department
                    .FirstOrDefaultAsync(d =>
                        d.DepartmentName.ToLower() == deptName.ToLower());

                if (dept == null)
                {
                    TempData["ErrorMessage"] = $"Invalid Department: {deptName}";
                    return RedirectToAction("Upload");
                }

                // Parsing safe values
                DateTime.TryParse(data[5], out var jd);
                decimal.TryParse(data[6], out var sal);

                bool isActive =
                    data[7]?.Trim().ToLower() == "yes" ||
                    data[7]?.Trim() == "1" ||
                    data[7]?.Trim().ToLower() == "true";

                employees.Add(new Employee
                {
                    EmployeeCode = employeeCode,
                    FirstName = data[1]?.Trim(),
                    LastName = data[2]?.Trim(),
                    Email = data[3]?.Trim(),
                    Phone = data[4]?.Trim(),
                    JoiningDate = jd,
                    Salary = sal,
                    IsActive = isActive,
                    DepartmentId = dept.ID
                });
            }

            // ==============================
            // STEP 3: UPSERT TO DB
            // ==============================
            int insertedCount = 0;

            foreach (var emp in employees)
            {
                bool exists = await _context.Employee
                    .AnyAsync(e => e.EmployeeCode == emp.EmployeeCode);

                if (!exists)
                {
                    await _context.Database.ExecuteSqlRawAsync(
                        "EXEC InsertOrUpdate @p0,@p1,@p2,@p3,@p4,@p5,@p6,@p7,@p8",
                        emp.EmployeeCode,
                        emp.FirstName,
                        emp.LastName,
                        emp.Email,
                        emp.Phone,
                        emp.JoiningDate,
                        emp.Salary,
                        emp.IsActive,
                        emp.DepartmentId
                    );

                    insertedCount++;
                }
            }
            int totalRecords = employees.Count;

            upload.TotalRecords = totalRecords;
          
            upload.IsSaved = true;
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] =
     $"{insertedCount} records inserted successfully.";
            return RedirectToAction("Upload");
        }
    }
}