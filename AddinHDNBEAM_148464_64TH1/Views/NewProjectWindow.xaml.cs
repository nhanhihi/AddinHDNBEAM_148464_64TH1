using System.Windows;
using WinForms = System.Windows.Forms;

namespace AddinHDNBeam_148464_64TH1.Views
{
    public partial class NewProjectWindow : Window
    {
        public string ProjectName => txtProjectName.Text;
        public string ProjectFolder => txtProjectFolder.Text;
        public string AccessFilePath => txtAccessFile.Text;

        public string LengthUnit => txtLengthUnit.Text;
        public string ForceUnit => txtForceUnit.Text;
        public string ConcreteGrade => ((System.Windows.Controls.ComboBoxItem)cbConcrete.SelectedItem).Content.ToString();
        public string SteelGrade => ((System.Windows.Controls.ComboBoxItem)cbSteel.SelectedItem).Content.ToString();

        public NewProjectWindow()
        {
            InitializeComponent();
        }

        private void BtnSelectFolder_Click(object sender, RoutedEventArgs e)
        {
            WinForms.FolderBrowserDialog dialog = new WinForms.FolderBrowserDialog();

            if (dialog.ShowDialog() == WinForms.DialogResult.OK)
            {
                txtProjectFolder.Text = dialog.SelectedPath;
            }
        }

        private void BtnSelectAccess_Click(object sender, RoutedEventArgs e)
        {
            Microsoft.Win32.OpenFileDialog dialog = new Microsoft.Win32.OpenFileDialog();
            dialog.Filter = "Access Database (*.accdb)|*.accdb";

            if (dialog.ShowDialog() == true)
            {
                txtAccessFile.Text = dialog.FileName;
            }
        }

        private void BtnCreate_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtProjectName.Text))
            {
                System.Windows.MessageBox.Show("Bạn chưa nhập tên mô hình.");
                return;
            }

            if (string.IsNullOrWhiteSpace(txtProjectFolder.Text))
            {
                System.Windows.MessageBox.Show("Bạn chưa chọn thư mục lưu mô hình.");
                return;
            }

            if (string.IsNullOrWhiteSpace(txtAccessFile.Text))
            {
                System.Windows.MessageBox.Show("Bạn chưa chọn file Access.");
                return;
            }

            

            DialogResult = true;
            Close();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}