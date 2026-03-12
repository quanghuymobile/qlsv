using System.Runtime.Serialization;

namespace qlsv
{
    [DataContract]
    public class LopHoc
    {
        [DataMember(Order = 1)]
        public string MaLop { get; set; }

        [DataMember(Order = 2)]
        public string TenLop { get; set; }
    }
}

