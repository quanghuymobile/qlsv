using System;
using System.Runtime.Serialization;

namespace qlsv
{
    [DataContract]
    public class Student
    {
        [DataMember(Order = 1)]
        public string MaSV { get; set; }

        [DataMember(Order = 2)]
        public string HoTen { get; set; }

        [DataMember(Order = 3)]
        public DateTime NgaySinh { get; set; }

        [DataMember(Order = 4)]
        public string GioiTinh { get; set; }

        [DataMember(Order = 5)]
        public string Lop { get; set; }

        [DataMember(Order = 6)]
        public string SDT { get; set; }

        [DataMember(Order = 7)]
        public string DiaChi { get; set; }
    }
}

