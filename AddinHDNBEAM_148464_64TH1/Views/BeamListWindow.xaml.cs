using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;

using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace AddinHDNBeam_148464_64TH1.Views
{
    public partial class BeamListWindow : Window
    {
        private readonly List<FamilyInstance> _beams;

        public BeamListWindow(List<FamilyInstance> beams)
        {
            InitializeComponent();

            _beams = beams;

            LoadData();
        }

        private void LoadData()
        {
            var beamData = _beams.Select((b, index) => new
            {
                STT = index + 1,
                CategoryName = GetCategoryName(b),
                BeamName = b.Name,
                BeamId = b.Id.Value,
                Section = b.Symbol.Name,
                Length = GetBeamLength(b)
            }).ToList();

            dgBeamList.ItemsSource = beamData;
        }

        private string GetCategoryName(FamilyInstance fi)
        {
            if (fi.Category == null) return "Khác";
            if (fi.Category.Id.Value == (long)BuiltInCategory.OST_StructuralColumns)
                return "Cột";
            if (fi.Category.Id.Value == (long)BuiltInCategory.OST_StructuralFraming)
                return "Dầm";
            return fi.Category.Name;
        }

        private double GetBeamLength(FamilyInstance beam)
        {
            LocationCurve location =
                beam.Location as LocationCurve;

            if (location == null)
            {
                return 0;
            }

            return location.Curve.Length;
        }

        private void BtnDetail_Click(object sender, RoutedEventArgs e)
        {
            if (dgBeamList.SelectedIndex < 0)
            {
                System.Windows.MessageBox.Show("Hãy chọn một cấu kiện.");
                return;
            }

            FamilyInstance beam = _beams[dgBeamList.SelectedIndex];

            if (beam.Category != null && beam.Category.Id.Value == (long)BuiltInCategory.OST_StructuralColumns)
            {
                System.Windows.MessageBox.Show(
                    "Cấu kiện được chọn là Cột (Column). Vui lòng chọn một Dầm (Beam) để triển khai cốt thép dầm!",
                    "HDNBEAM",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            // Mở BeamRebarDeployWindow trực tiếp trên đầu BeamListWindow để giữ API Context của Revit liên tục
            BeamRebarDeployWindow window = new BeamRebarDeployWindow(beam);
            window.ShowDialog();

            this.Close();
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}