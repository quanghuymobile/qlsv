namespace StudentManagement.Models
{
    public class Student
    {
        public int Id { get; set; }
        public string MaSinhVien { get; set; } = string.Empty;
        public string HoTen { get; set; } = string.Empty;
        public DateTime NgaySinh { get; set; }
        public string Lop { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }
}
