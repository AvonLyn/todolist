using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Todolist.Services
{
    public static class UiUtil
    {
        /// <summary>事件源是否位于按钮/勾选框等交互控件上（这些区域不应触发窗口拖动）。</summary>
        public static bool IsOnInteractive(object originalSource)
        {
            var d = originalSource as DependencyObject;
            while (d != null)
            {
                if (d is ButtonBase) return true;
                d = VisualTreeHelper.GetParent(d);
            }
            return false;
        }
    }
}
