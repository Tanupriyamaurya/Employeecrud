namespace EmployeeCrud.Models
{
    public class ProfileUpload
    {
        public int Id { get; set; }

        public string DataProfile { get; set; }

        public string FileName { get; set; }

        public long FileSize { get; set; }

        public int TotalRecords { get; set; }


        public DateTime UploadedDate { get; set; }
        public bool IsSaved { get; set; }
    }
}
