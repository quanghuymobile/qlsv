using StudentManagement.Models;

namespace StudentManagement.Data
{
    public static class StudentData
    {
        private static List<Student> _students = new List<Student>
        {
            new Student { Id = 1, MaSinhVien = "SV001", HoTen = "Nguyễn Văn A", NgaySinh = new DateTime(2002, 1, 15), Lop = "CNTT1", Email = "nva@example.com" },
            new Student { Id = 2, MaSinhVien = "SV002", HoTen = "Trần Thị B", NgaySinh = new DateTime(2002, 5, 20), Lop = "CNTT2", Email = "ttb@example.com" },
            new Student { Id = 3, MaSinhVien = "SV003", HoTen = "Lê Văn C", NgaySinh = new DateTime(2003, 3, 10), Lop = "CNTT1", Email = "lvc@example.com" }
        };

        private static int _nextId = 4;

        public static List<Student> GetAll() => _students;

        public static Student? GetById(int id) => _students.FirstOrDefault(s => s.Id == id);

        public static void Add(Student student)
        {
            student.Id = _nextId++;
            _students.Add(student);
        }

        public static void Update(Student student)
        {
            var existing = GetById(student.Id);
            if (existing != null)
            {
                existing.MaSinhVien = student.MaSinhVien;
                existing.HoTen = student.HoTen;
                existing.NgaySinh = student.NgaySinh;
                existing.Lop = student.Lop;
                existing.Email = student.Email;
            }
        }

        public static void Delete(int id)
        {
            var student = GetById(id);
            if (student != null)
            {
                _students.Remove(student);
            }
        }
    }
}
