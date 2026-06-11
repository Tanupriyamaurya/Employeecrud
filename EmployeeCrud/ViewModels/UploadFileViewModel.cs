using Microsoft.AspNetCore.Http;

namespace EmployeeCrud.ViewModels
{
    public class UploadFileViewModel
    {
        public string DataProfile { get; set; }

        public IFormFile File { get; set; }
    }
}