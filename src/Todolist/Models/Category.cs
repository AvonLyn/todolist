using System.Runtime.Serialization;

namespace Todolist.Models
{
    [DataContract]
    public class Category
    {
        [DataMember] public string Name { get; set; } = "";

        /// <summary>十六进制颜色，如 #F8A5C2。</summary>
        [DataMember] public string Color { get; set; } = "#F8A5C2";

        /// <summary>导航图标（emoji 或单字符）。</summary>
        [DataMember] public string Icon { get; set; } = "♡";
    }
}
