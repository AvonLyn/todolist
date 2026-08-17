using System.Windows;

namespace Todolist.Views
{
    public partial class ConfirmDialog : Window
    {
        public bool Confirmed { get; private set; }

        public ConfirmDialog(string message, string okText = "确定")
        {
            InitializeComponent();
            messageText.Text = message;
            okButton.Content = okText;
        }

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            Confirmed = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) => Close();

        public static bool Show(Window owner, string message, string okText = "确定")
        {
            var dlg = new ConfirmDialog(message, okText);
            if (owner != null) dlg.Owner = owner;
            dlg.ShowDialog();
            return dlg.Confirmed;
        }
    }
}
