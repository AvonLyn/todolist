using System.Runtime.Serialization;

namespace Todolist.Services
{
    [DataContract]
    public class Settings
    {
        [DataMember] public bool WidgetVisible { get; set; } = true;
        [DataMember] public double WidgetLeft { get; set; } = double.NaN;
        [DataMember] public double WidgetTop { get; set; } = double.NaN;
        [DataMember] public double WidgetOpacity { get; set; } = 0.95;
    }
}
