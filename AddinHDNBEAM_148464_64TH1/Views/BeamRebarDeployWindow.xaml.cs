using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using AddinHDNBeam_148464_64TH1.Services;
using AddinHDNBeam_148464_64TH1.Models;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace AddinHDNBeam_148464_64TH1.Views
{
    public partial class BeamRebarDeployWindow : Window
    {
        private readonly FamilyInstance _beam;
        private readonly BeamObject _beamObject;
        private int _activeStirrupSpanIdx = 0;
        private readonly RebarDeployHandler _handler;
        private readonly ExternalEvent _externalEvent;

        private System.Collections.ObjectModel.ObservableCollection<AdditionalBarItem> _bottomBarItems = new System.Collections.ObjectModel.ObservableCollection<AdditionalBarItem>();
        private System.Collections.ObjectModel.ObservableCollection<SupportBarItem> _supportBarItems = new System.Collections.ObjectModel.ObservableCollection<SupportBarItem>();

        public BeamRebarDeployWindow(FamilyInstance beam)
        {
            InitializeComponent();
            _beam = beam;
            _handler = new RebarDeployHandler();
            _externalEvent = ExternalEvent.Create(_handler);
            
            // 1. Phân tích hình học dầm Revit sang dầm liên tục nhiều nhịp
            _beamObject = BeamGeometryService.AnalyzeBeam(beam.Document, beam);

            // 2. Nạp dữ liệu lên giao diện
            InitializeSpanComboBoxes();
            LoadSecondaryBeamsGrid();

            // 3. Liên kết DataGrid và nạp dữ liệu gia cường mặc định
            dgSideRebar.ItemsSource = _bottomBarItems;
            dgSupportRebar.ItemsSource = _supportBarItems;
            LoadDefaultAdditionalRebars();

            // Khởi tạo liên kết dữ liệu cho preview control
            beamPreview.SetData(_beamObject, _bottomBarItems, _supportBarItems);

            // Đăng ký sự kiện vẽ lại khi cốt thép gia cường bụng hoặc gối thay đổi
            _bottomBarItems.CollectionChanged += (s, ev) => beamPreview.Redraw();
            _supportBarItems.CollectionChanged += (s, ev) => beamPreview.Redraw();
            
            // Đăng ký sự kiện thay đổi nhịp đai
            cbStirrupSpan.SelectionChanged += CbStirrupSpan_SelectionChanged;

            // Đăng ký sự kiện thay đổi giá trị đai trong TextBox để vẽ lại đai động tức thời
            txtL1.TextChanged += StirrupInput_Changed;
            txtL2.TextChanged += StirrupInput_Changed;
            txtL3.TextChanged += StirrupInput_Changed;
            txtS1.TextChanged += StirrupInput_Changed;
            txtS2.TextChanged += StirrupInput_Changed;
            txtS3.TextChanged += StirrupInput_Changed;

            // Load nhịp đầu tiên lên giao diện
            if (_beamObject.Spans.Count > 0)
            {
                cbStirrupSpan.SelectedIndex = 0;
                CbStirrupSpan_SelectionChanged(null, null);
            }
        }

        private void InitializeSpanComboBoxes()
        {
            cbStirrupSpan.Items.Clear();
            cbAddSideSpan.Items.Clear();
            cbSupportSpan.Items.Clear();
            cbSpecialStirrupSpan.Items.Clear();
            cbStartSpan.Items.Clear();
            cbEndSpan.Items.Clear();

            // Nạp các nhịp
            for (int i = 0; i < _beamObject.Spans.Count; i++)
            {
                var span = _beamObject.Spans[i];
                cbStirrupSpan.Items.Add(new ComboBoxItem { Content = $"Nhịp {span.SpanIndex}" });
                cbAddSideSpan.Items.Add(new ComboBoxItem { Content = $"Nhịp {span.SpanIndex}" });
                cbSpecialStirrupSpan.Items.Add(new ComboBoxItem { Content = $"Nhịp {span.SpanIndex}" });
                cbStartSpan.Items.Add(new ComboBoxItem { Content = $"Nhịp {span.SpanIndex}" });
                cbEndSpan.Items.Add(new ComboBoxItem { Content = $"Nhịp {span.SpanIndex}" });
            }

            // Nạp các gối đỡ
            for (int i = 0; i < _beamObject.Supports.Count; i++)
            {
                var support = _beamObject.Supports[i];
                cbSupportSpan.Items.Add(new ComboBoxItem { Content = $"Gối {i + 1} ({support.Name})" });
            }

            cbStirrupSpan.SelectedIndex = 0;
            cbAddSideSpan.SelectedIndex = 0;
            cbSupportSpan.SelectedIndex = 0;
            cbSpecialStirrupSpan.SelectedIndex = 0;
            cbStartSpan.SelectedIndex = 0;
            cbEndSpan.SelectedIndex = 0;
        }

        private void LoadDefaultAdditionalRebars()
        {
            _bottomBarItems.Clear();
            _supportBarItems.Clear();

            // Nhịp dầm gia cường bụng mặc định (2Ø20)
            foreach (var span in _beamObject.Spans)
            {
                double clearL = span.ClearLength;
                _bottomBarItems.Add(new AdditionalBarItem
                {
                    Layer = 1,
                    Diameter = 20,
                    Count = 2,
                    StartSpan = $"Nhịp {span.SpanIndex}",
                    EndSpan = $"Nhịp {span.SpanIndex}",
                    StartLength = Math.Round(clearL * 0.15 * 1000.0),
                    EndLength = Math.Round(clearL * 0.15 * 1000.0),
                    TotalLength = Math.Round(clearL * 0.7 * 1000.0)
                });
            }

            // Gối dầm gia cường gối mặc định (2Ø18)
            for (int i = 0; i < _beamObject.Supports.Count; i++)
            {
                var support = _beamObject.Supports[i];
                double L_left = (i > 0) ? _beamObject.Spans[i - 1].ClearLength : 0;
                double L_right = (i < _beamObject.Spans.Count) ? _beamObject.Spans[i].ClearLength : 0;
                double extendLeft = L_left > 0 ? L_left / 3.0 : 0.5;
                double extendRight = L_right > 0 ? L_right / 3.0 : 0.5;

                _supportBarItems.Add(new SupportBarItem
                {
                    Layer = 1,
                    Diameter = 18,
                    Count = 2,
                    SupportName = $"Gối {i + 1} ({support.Name})",
                    LeftLength = Math.Round(extendLeft * 1000.0),
                    RightLength = Math.Round(extendRight * 1000.0)
                });
            }
        }

        private void BtnAddBottom_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int layer = int.Parse(((ComboBoxItem)cbAddSideLayer.SelectedItem).Content.ToString());
                int dia = int.Parse(((ComboBoxItem)cbAddSideDia.SelectedItem).Content.ToString());
                int count = int.Parse(((ComboBoxItem)cbAddSideCount.SelectedItem).Content.ToString());
                string startSpan = ((ComboBoxItem)cbStartSpan.SelectedItem).Content.ToString();
                string endSpan = ((ComboBoxItem)cbEndSpan.SelectedItem).Content.ToString();
                double startLen = double.Parse(txtStartLength.Text);
                double endLen = double.Parse(txtEndLength.Text);

                double totalLen = 0;
                int startIdx = int.Parse(startSpan.Replace("Nhịp ", "")) - 1;
                int endIdx = int.Parse(endSpan.Replace("Nhịp ", "")) - 1;

                if (startIdx >= 0 && endIdx >= startIdx && endIdx < _beamObject.Spans.Count)
                {
                    double startPos = _beamObject.Supports[startIdx].Position + (_beamObject.Supports[startIdx].Width / 2.0) + (startLen / 1000.0);
                    double endPos = _beamObject.Supports[endIdx + 1].Position - (_beamObject.Supports[endIdx + 1].Width / 2.0) - (endLen / 1000.0);
                    totalLen = Math.Round((endPos - startPos) * 1000.0);
                }

                if (totalLen <= 0)
                {
                    System.Windows.MessageBox.Show("Chiều dài thép gia cường không hợp lệ. Vui lòng kiểm tra lại vị trí bắt đầu và kết thúc.");
                    return;
                }

                _bottomBarItems.Add(new AdditionalBarItem
                {
                    Layer = layer,
                    Diameter = dia,
                    Count = count,
                    StartSpan = startSpan,
                    EndSpan = endSpan,
                    StartLength = startLen,
                    EndLength = endLen,
                    TotalLength = totalLen
                });
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show("Lỗi nhập liệu: " + ex.Message);
            }
        }

        private void BtnDeleteBottom_Click(object sender, RoutedEventArgs e)
        {
            var selected = dgSideRebar.SelectedItem as AdditionalBarItem;
            if (selected != null)
            {
                _bottomBarItems.Remove(selected);
            }
        }

        private void BtnClearBottom_Click(object sender, RoutedEventArgs e)
        {
            _bottomBarItems.Clear();
        }

        private void BtnAddSupport_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int layer = int.Parse(((ComboBoxItem)cbSupportLayer.SelectedItem).Content.ToString());
                int dia = int.Parse(((ComboBoxItem)cbSupportDia.SelectedItem).Content.ToString());
                int count = int.Parse(((ComboBoxItem)cbSupportCount.SelectedItem).Content.ToString());
                string supportName = ((ComboBoxItem)cbSupportSpan.SelectedItem).Content.ToString();

                int supportIdx = cbSupportSpan.SelectedIndex;
                double L_left = (supportIdx > 0) ? _beamObject.Spans[supportIdx - 1].ClearLength : 0;
                double L_right = (supportIdx < _beamObject.Spans.Count) ? _beamObject.Spans[supportIdx].ClearLength : 0;

                double extendLeft = L_left > 0 ? L_left / 3.0 : 0.5;
                double extendRight = L_right > 0 ? L_right / 3.0 : 0.5;

                _supportBarItems.Add(new SupportBarItem
                {
                    Layer = layer,
                    Diameter = dia,
                    Count = count,
                    SupportName = supportName,
                    LeftLength = Math.Round(extendLeft * 1000.0),
                    RightLength = Math.Round(extendRight * 1000.0)
                });
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show("Lỗi nhập liệu: " + ex.Message);
            }
        }

        private void BtnDeleteSupport_Click(object sender, RoutedEventArgs e)
        {
            var selected = dgSupportRebar.SelectedItem as SupportBarItem;
            if (selected != null)
            {
                _supportBarItems.Remove(selected);
            }
        }

        private void BtnClearSupport_Click(object sender, RoutedEventArgs e)
        {
            _supportBarItems.Clear();
        }

        private void LoadSecondaryBeamsGrid()
        {
            int dia = 8;
            int count = 3;
            try
            {
                if (cbHangerDia != null && cbHangerDia.SelectedItem != null)
                {
                    dia = int.Parse(((ComboBoxItem)cbHangerDia.SelectedItem).Content.ToString());
                }
                if (cbHangerCount != null && cbHangerCount.SelectedItem != null)
                {
                    count = int.Parse(((ComboBoxItem)cbHangerCount.SelectedItem).Content.ToString());
                }
            }
            catch {}

            var secBeamsList = _beamObject.SecondaryBeams.Select((sb, idx) => new
            {
                STT = idx + 1,
                Name = sb.Name,
                Position = sb.Position,
                Width = sb.Width * 1000.0, // sang mm
                HangerRebar = $"{count}Ø{dia}"
            }).ToList();

            dgSecondaryBeams.ItemsSource = secBeamsList;
        }

        private void CbStirrupSpan_SelectionChanged(object? sender, SelectionChangedEventArgs? e)
        {
            if (_beamObject == null) return;

            // 1. Lưu cấu hình của nhịp trước đó
            if (_activeStirrupSpanIdx >= 0 && _activeStirrupSpanIdx < _beamObject.Spans.Count)
            {
                var prevSpan = _beamObject.Spans[_activeStirrupSpanIdx];
                if (double.TryParse(txtL1.Text, out double l1) &&
                    double.TryParse(txtL2.Text, out double l2) &&
                    double.TryParse(txtL3.Text, out double l3) &&
                    int.TryParse(txtS1.Text, out int s1) &&
                    int.TryParse(txtS2.Text, out int s2) &&
                    int.TryParse(txtS3.Text, out int s3))
                {
                    prevSpan.L1 = l1 / 1000.0;
                    prevSpan.L2 = l2 / 1000.0;
                    prevSpan.L3 = l3 / 1000.0;
                    prevSpan.S1 = s1;
                    prevSpan.S2 = s2;
                    prevSpan.S3 = s3;
                }
            }

            // 2. Tải cấu hình của nhịp mới được chọn
            int newIdx = cbStirrupSpan.SelectedIndex;
            if (newIdx >= 0 && newIdx < _beamObject.Spans.Count)
            {
                _activeStirrupSpanIdx = newIdx;
                var span = _beamObject.Spans[newIdx];

                // Nếu nhịp chưa được tính toán phân vùng đai, khởi tạo mặc định L/4, L/2, L/4
                if (span.L1 == 0 && span.L2 == 0 && span.L3 == 0)
                {
                    span.L1 = span.ClearLength / 4.0;
                    span.L2 = span.ClearLength / 2.0;
                    span.L3 = span.ClearLength / 4.0;
                }

                txtL1.Text = ((int)(span.L1 * 1000.0)).ToString();
                txtL2.Text = ((int)(span.L2 * 1000.0)).ToString();
                txtL3.Text = ((int)(span.L3 * 1000.0)).ToString();

                txtS1.Text = span.S1.ToString();
                txtS2.Text = span.S2.ToString();
                txtS3.Text = span.S3.ToString();

                if (beamPreview != null)
                {
                    beamPreview.ActiveSpanIndex = newIdx;
                    beamPreview.Redraw();
                }
            }
        }

        private void StirrupInput_Changed(object sender, TextChangedEventArgs e)
        {
            if (_beamObject == null || cbStirrupSpan == null || cbStirrupSpan.SelectedIndex < 0) return;

            var span = _beamObject.Spans[cbStirrupSpan.SelectedIndex];
            if (double.TryParse(txtL1.Text, out double l1) &&
                double.TryParse(txtL2.Text, out double l2) &&
                double.TryParse(txtL3.Text, out double l3) &&
                int.TryParse(txtS1.Text, out int s1) &&
                int.TryParse(txtS2.Text, out int s2) &&
                int.TryParse(txtS3.Text, out int s3))
            {
                span.L1 = l1 / 1000.0;
                span.L2 = l2 / 1000.0;
                span.L3 = l3 / 1000.0;
                span.S1 = s1;
                span.S2 = s2;
                span.S3 = s3;

                if (beamPreview != null)
                {
                    beamPreview.Redraw();
                }
            }
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            // Lưu lại nhịp đai đang hiển thị trước khi chạy lệnh
            CbStirrupSpan_SelectionChanged(null, null);

            // Thu thập cấu hình thép chủ chung từ giao diện
            BeamRebarData commonData = GetRebarData();

            // Đồng bộ thép dọc vào toàn bộ các nhịp dầm
            foreach (var span in _beamObject.Spans)
            {
                span.RebarData.TopDiameter = commonData.TopDiameter;
                span.RebarData.TopCount = commonData.TopCount;
                span.RebarData.BottomDiameter = commonData.BottomDiameter;
                span.RebarData.BottomCount = commonData.BottomCount;
                span.RebarData.SideDiameter = commonData.SideDiameter;
                span.RebarData.SideLayer = commonData.SideLayer;
                
                // Đồng bộ đường kính đai từ Tab Thép Đai
                span.RebarData.StirrupDiameter = int.Parse(((ComboBoxItem)cbStirrupDiaDeploy.SelectedItem).Content.ToString());
            }

            // Thu thập cấu hình thép gia cường từ các Tab riêng biệt
            int supportDia = 18;
            int supportCount = 2;
            try
            {
                if (cbSupportDia.SelectedItem != null)
                {
                    supportDia = int.Parse(((ComboBoxItem)cbSupportDia.SelectedItem).Content.ToString());
                }
                if (cbSupportCount.SelectedItem != null)
                {
                    supportCount = int.Parse(((ComboBoxItem)cbSupportCount.SelectedItem).Content.ToString());
                }
            }
            catch { }

            int spanBottomDia = 20;
            int spanBottomCount = 2;
            try
            {
                if (cbAddSideDia.SelectedItem != null)
                {
                    spanBottomDia = int.Parse(((ComboBoxItem)cbAddSideDia.SelectedItem).Content.ToString());
                }
                if (cbAddSideCount.SelectedItem != null)
                {
                    spanBottomCount = int.Parse(((ComboBoxItem)cbAddSideCount.SelectedItem).Content.ToString());
                }
            }
            catch { }

            int hangerDia = 8;
            int hangerCount = 3;
            try
            {
                if (cbHangerDia.SelectedItem != null)
                {
                    hangerDia = int.Parse(((ComboBoxItem)cbHangerDia.SelectedItem).Content.ToString());
                }
                if (cbHangerCount.SelectedItem != null)
                {
                    hangerCount = int.Parse(((ComboBoxItem)cbHangerCount.SelectedItem).Content.ToString());
                }
            }
            catch { }

            int specialDia = 10;
            double specialSpacing = 0;
            bool isHook = true;
            try
            {
                if (cbSpecialStirrupDia.SelectedItem != null)
                {
                    specialDia = int.Parse(((ComboBoxItem)cbSpecialStirrupDia.SelectedItem).Content.ToString());
                }
                if (double.TryParse(txtSpecialStirrupSpacing.Text, out double val))
                {
                    specialSpacing = val;
                }
                isHook = rbSpecialHook.IsChecked == true;
            }
            catch { }

            _handler.Beam = _beam;
            _handler.BeamObj = _beamObject;
            _handler.CommonData = commonData;
            _handler.SupportBarItems = _supportBarItems.ToList();
            _handler.BottomBarItems = _bottomBarItems.ToList();
            _handler.HangerDia = hangerDia;
            _handler.HangerCount = hangerCount;
            _handler.SpecialDia = specialDia;
            _handler.SpecialSpacing = specialSpacing;
            _handler.IsHook = isHook;

            _externalEvent.Raise();

            this.Close();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void BtnResetStirrupLayout_Click(object sender, RoutedEventArgs e)
        {
            if (cbStirrupSpan.SelectedIndex < 0) return;
            var span = _beamObject.Spans[cbStirrupSpan.SelectedIndex];

            double lVal = span.ClearLength * 1000.0;
            txtL1.Text = ((int)(lVal / 4.0)).ToString();
            txtL2.Text = ((int)(lVal / 2.0)).ToString();
            txtL3.Text = ((int)(lVal / 4.0)).ToString();

            txtS1.Text = "100";
            txtS2.Text = "200";
            txtS3.Text = "100";

            System.Windows.MessageBox.Show(
                "Đã đặt lại bố trí thép đai của nhịp này theo tỷ lệ L/4 - L/2 - L/4.",
                "HDNBEAM");
        }

        private void tabRebarDeploy_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (beamPreview == null) return;

            if (tabRebarDeploy.SelectedIndex == 0)
                beamPreview.SetMode("MainBar");
            else if (tabRebarDeploy.SelectedIndex == 1)
                beamPreview.SetMode("Stirrup");
            else if (tabRebarDeploy.SelectedIndex == 2)
                beamPreview.SetMode("AdditionalBottom");
            else if (tabRebarDeploy.SelectedIndex == 3)
                beamPreview.SetMode("AdditionalTop");
            else if (tabRebarDeploy.SelectedIndex == 4)
                beamPreview.SetMode("SecondaryBeam");
            else if (tabRebarDeploy.SelectedIndex == 5)
                beamPreview.SetMode("SpecialStirrup");
        }

        private BeamRebarData GetRebarData()
        {
            BeamRebarData data = new BeamRebarData();

            data.TopDiameter = int.Parse(((ComboBoxItem)cbTopDia1.SelectedItem).Content.ToString());
            data.TopCount = int.Parse(((ComboBoxItem)cbTopCount1.SelectedItem).Content.ToString());
            data.TopLayer = int.Parse(((ComboBoxItem)cbTopLayer.SelectedItem).Content.ToString());
            data.BottomDiameter = int.Parse(((ComboBoxItem)cbBottomDia1.SelectedItem).Content.ToString());
            data.BottomCount = int.Parse(((ComboBoxItem)cbBottomCount1.SelectedItem).Content.ToString());
            data.BottomLayer = int.Parse(((ComboBoxItem)cbBottomLayer.SelectedItem).Content.ToString());
            data.SideDiameter = int.Parse(((ComboBoxItem)cbSideDia.SelectedItem).Content.ToString());
            data.SideLayer = int.Parse(((ComboBoxItem)cbSideLayer.SelectedItem).Content.ToString());
            data.StirrupDiameter = int.Parse(((ComboBoxItem)cbStirrupDiaDeploy.SelectedItem).Content.ToString());
            data.StirrupSpacing = int.Parse(txtS2.Text);

            return data;
        }

        private void RebarValueChanged(object sender, SelectionChangedEventArgs e)
        {
            if (beamPreview == null) return;

            if (cbTopLayer?.SelectedItem == null) return;
            if (cbTopCount1?.SelectedItem == null) return;
            if (cbTopDia1?.SelectedItem == null) return;

            if (cbBottomLayer?.SelectedItem == null) return;
            if (cbBottomCount1?.SelectedItem == null) return;
            if (cbBottomDia1?.SelectedItem == null) return;

            if (cbSideLayer?.SelectedItem == null) return;
            if (cbSideDia?.SelectedItem == null) return;

            int topLayer = int.Parse(((ComboBoxItem)cbTopLayer.SelectedItem).Content.ToString());
            int topCount = int.Parse(((ComboBoxItem)cbTopCount1.SelectedItem).Content.ToString());
            int topDia = int.Parse(((ComboBoxItem)cbTopDia1.SelectedItem).Content.ToString());

            int bottomLayer = int.Parse(((ComboBoxItem)cbBottomLayer.SelectedItem).Content.ToString());
            int bottomCount = int.Parse(((ComboBoxItem)cbBottomCount1.SelectedItem).Content.ToString());
            int bottomDia = int.Parse(((ComboBoxItem)cbBottomDia1.SelectedItem).Content.ToString());

            int sideLayer = int.Parse(((ComboBoxItem)cbSideLayer.SelectedItem).Content.ToString());
            int sideDia = int.Parse(((ComboBoxItem)cbSideDia.SelectedItem).Content.ToString());

            beamPreview.Refresh(
                topLayer,
                topCount,
                topDia,
                bottomLayer,
                bottomCount,
                bottomDia,
                sideLayer,
                sideDia);
        }

        private void BtnResetAll_Click(object sender, RoutedEventArgs e)
        {
            LoadDefaultAdditionalRebars();
            System.Windows.MessageBox.Show("Đã khôi phục thiết lập cốt thép gia cường mặc định thành công!", "HDNBEAM");
        }

        private void btnUpdateHanger_Click(object sender, RoutedEventArgs e)
        {
            LoadSecondaryBeamsGrid();
            System.Windows.MessageBox.Show("Đã cập nhật cấu hình đai treo dầm phụ vào bảng danh sách!", "HDNBEAM");
        }

        private void BtnSelectSecondaryBeams_Click(object sender, RoutedEventArgs e)
        {
            this.Hide();
            try
            {
                var uiDoc = new Autodesk.Revit.UI.UIApplication(_beam.Document.Application).ActiveUIDocument;
                var refList = uiDoc.Selection.PickObjects(
                    ObjectType.Element,
                    new BeamSelectionFilter(),
                    "Chọn các dầm phụ giao cắt với dầm chính, nhấn ESC khi hoàn thành.");

                if (refList != null && refList.Count > 0)
                {
                    _beamObject.SecondaryBeams.Clear();
                    foreach (var r in refList)
                    {
                        var otherBeam = _beam.Document.GetElement(r) as FamilyInstance;
                        if (otherBeam != null && otherBeam.Id != _beam.Id)
                        {
                            LocationCurve beamLoc = _beam.Location as LocationCurve;
                            LocationCurve otherLoc = otherBeam.Location as LocationCurve;
                            if (beamLoc != null && otherLoc != null)
                            {
                                IntersectionResult intersect = beamLoc.Curve.Project(otherLoc.Curve.GetEndPoint(0));
                                double pos = 0;
                                if (intersect != null) pos = beamLoc.Curve.GetEndPoint(0).DistanceTo(intersect.XYZPoint) * 0.3048;

                                double width = 0.22;
                                try {
                                    width = otherBeam.Symbol.LookupParameter("b")?.AsDouble() * 0.3048 ?? 0.22;
                                } catch {}

                                _beamObject.SecondaryBeams.Add(new SecondaryBeamData
                                {
                                    ElementId = otherBeam.Id.ToString(),
                                    Name = otherBeam.Name,
                                    Position = pos,
                                    Width = width
                                });
                            }
                        }
                    }
                    LoadSecondaryBeamsGrid();
                    System.Windows.MessageBox.Show($"Đã chọn và cập nhật {_beamObject.SecondaryBeams.Count} dầm phụ giao cắt!", "HDNBEAM");
                }
            }
            catch (Exception)
            {
                // ESC
            }
            finally
            {
                this.Show();
            }
        }

        private void BtnSelectSupports_Click(object sender, RoutedEventArgs e)
        {
            this.Hide();
            try
            {
                var uiDoc = new Autodesk.Revit.UI.UIApplication(_beam.Document.Application).ActiveUIDocument;
                var refList = uiDoc.Selection.PickObjects(
                    ObjectType.Element,
                    new ColumnSelectionFilter(),
                    "Chọn các cột làm gối đỡ cho dầm, nhấn ESC khi hoàn thành.");

                if (refList != null && refList.Count > 0)
                {
                    _beamObject.Supports.Clear();
                    foreach (var r in refList)
                    {
                        var col = _beam.Document.GetElement(r) as FamilyInstance;
                        if (col != null)
                        {
                            LocationPoint colLoc = col.Location as LocationPoint;
                            LocationCurve beamLoc = _beam.Location as LocationCurve;
                            if (colLoc != null && beamLoc != null)
                            {
                                IntersectionResult intersect = beamLoc.Curve.Project(colLoc.Point);
                                double pos = 0;
                                if (intersect != null) pos = beamLoc.Curve.GetEndPoint(0).DistanceTo(intersect.XYZPoint) * 0.3048;

                                double colWidth = 0.45;
                                try {
                                    BoundingBoxXYZ box = col.get_BoundingBox(null);
                                    if (box != null) colWidth = Math.Max(box.Max.X - box.Min.X, box.Max.Y - box.Min.Y) * 0.3048;
                                } catch {}

                                _beamObject.Supports.Add(new SupportData
                                {
                                    ElementId = col.Id.ToString(),
                                    Name = col.Name,
                                    Position = pos,
                                    Width = colWidth,
                                    Type = SupportType.COLUMN
                                });
                            }
                        }
                    }
                    _beamObject.Supports = _beamObject.Supports.OrderBy(s => s.Position).ToList();
                    _beamObject.Spans = BeamGeometryService.AnalyzeBeam(_beam.Document, _beam).Spans;
                    
                    InitializeSpanComboBoxes();
                    LoadDefaultAdditionalRebars();
                    System.Windows.MessageBox.Show($"Đã cập nhật {_beamObject.Supports.Count} gối đỡ và phân chia lại nhịp dầm thành công!", "HDNBEAM");
                }
            }
            catch (Exception)
            {
                // ESC
            }
            finally
            {
                this.Show();
            }
        }

        private bool _isTranslating = false;
        private void Language_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isTranslating) return;
            _isTranslating = true;

            var cb = sender as System.Windows.Controls.ComboBox;
            if (cb == null || cb.SelectedItem == null) 
            {
                _isTranslating = false;
                return;
            }

            string lang = ((System.Windows.Controls.ComboBoxItem)cb.SelectedItem).Content.ToString();
            
            // Đồng bộ combobox ngôn ngữ
            if (cbLang1 != null && cbLang2 != null && cbLang3 != null)
            {
                int index = cb.SelectedIndex;
                cbLang1.SelectedIndex = index;
                cbLang2.SelectedIndex = index;
                cbLang3.SelectedIndex = index;
            }

            TranslateUI(lang);
            _isTranslating = false;
        }

        private void TranslateUI(string lang)
        {
            bool isVi = lang == "Vietnamese";
            
            // 0. Dịch tiêu đề cửa sổ chính
            this.Title = isVi ? "TRIỂN KHAI THÉP DẦM" : "BEAM REBAR DEPLOYMENT";

            // 1. Dịch tiêu đề các Tab
            if (tabMainBars != null) tabMainBars.Header = isVi ? "Thép Chủ" : "Longitudinal Rebar";
            if (tabStirrups != null) tabStirrups.Header = isVi ? "Thép Đai" : "Stirrup";
            if (tabBottomAdd != null) tabBottomAdd.Header = isVi ? "Thép Gia Cường Bụng" : "Bottom Add. Rebar";
            if (tabTopAdd != null) tabTopAdd.Header = isVi ? "Thép Gia Cường Gối" : "Top Add. Rebar";
            if (tabSecondary != null) tabSecondary.Header = isVi ? "Dầm phụ" : "Secondary Beam";
            if (tabSpecialStirrup != null) tabSpecialStirrup.Header = isVi ? "Thép Đai Khác" : "Special Stirrup";

            // 2. Dịch các phần tử trong Tab Thép Chủ (Longitudinal Rebar)
            if (gbTopRebar != null) gbTopRebar.Header = isVi ? "THÉP TRÊN" : "TOP REBAR";
            if (lblTopLayer != null) lblTopLayer.Text = isVi ? "Số lớp thép chủ" : "Number of layers";
            if (lblTopDia != null) lblTopDia.Text = isVi ? "Lớp thứ nhất" : "First layer diameter";
            if (lblTopCount != null) lblTopCount.Text = isVi ? "Số thanh" : "Bar count";

            if (gbBottomRebar != null) gbBottomRebar.Header = isVi ? "THÉP DƯỚI" : "BOTTOM REBAR";
            if (lblBottomLayer != null) lblBottomLayer.Text = isVi ? "Số lớp thép chủ" : "Number of layers";
            if (lblBottomDia != null) lblBottomDia.Text = isVi ? "Lớp thứ nhất" : "First layer diameter";
            if (lblBottomCount != null) lblBottomCount.Text = isVi ? "Số thanh" : "Bar count";

            if (gbSideRebarGroup != null) gbSideRebarGroup.Header = isVi ? "THÉP GIÁ" : "SIDE REBAR";
            if (lblSideLayer != null) lblSideLayer.Text = isVi ? "Số lớp thép giá" : "Number of layers";
            if (lblSideDia != null) lblSideDia.Text = isVi ? "Đường kính" : "Diameter";
            if (chkSideStirrup != null) chkSideStirrup.Content = isVi ? "Đai C cho thép giá" : "C-Stirrup for side rebar";
            if (lblSideStirrupDia != null) lblSideStirrupDia.Text = isVi ? "Đường kính đai C" : "C-Stirrup diameter";
            if (lblSideStirrupSpacing != null) lblSideStirrupSpacing.Text = isVi ? "Khoảng cách đai C" : "C-Stirrup spacing";

            // 3. Dịch các phần tử trong Tab Thép Đai (Stirrup)
            if (gbStirrupInfo != null) gbStirrupInfo.Header = isVi ? "THÔNG TIN THÉP ĐAI" : "STIRRUP INFO";
            if (lblStirrupSpan != null) lblStirrupSpan.Text = isVi ? "Nhịp dầm" : "Beam span";
            if (lblStirrupShape != null) lblStirrupShape.Text = isVi ? "Hình dạng thép" : "Rebar shape";
            if (lblStirrupDia != null) lblStirrupDia.Text = isVi ? "Đường kính" : "Diameter";

            if (gbStirrupInput != null) gbStirrupInput.Header = isVi ? "THÔNG TIN ĐẦU VÀO" : "INPUT DATA";
            if (lblStirrupLayout != null) lblStirrupLayout.Text = isVi ? "Kiểu bố trí" : "Layout type";
            if (lblStirrupLength != null) lblStirrupLength.Text = isVi ? "Chiều dài" : "Length";
            if (lblStirrupSpacing != null) lblStirrupSpacing.Text = isVi ? "Khoảng cách" : "Spacing";

            // 4. Dịch tiêu đề các cột của DataGrid dầm phụ
            if (dgSecondaryBeams != null && dgSecondaryBeams.Columns.Count > 0)
            {
                dgSecondaryBeams.Columns[0].Header = isVi ? "STT" : "No.";
                dgSecondaryBeams.Columns[1].Header = isVi ? "Tên dầm phụ" : "Secondary Beam";
                dgSecondaryBeams.Columns[2].Header = isVi ? "Vị trí (m)" : "Position (m)";
                dgSecondaryBeams.Columns[3].Header = isVi ? "Bề rộng (mm)" : "Width (mm)";
                dgSecondaryBeams.Columns[4].Header = isVi ? "Đai treo" : "Hanger Rebar";
            }
        }
    }

    public class BeamSelectionFilter : ISelectionFilter
    {
        public bool AllowElement(Element elem)
        {
            return elem is FamilyInstance fi && fi.Category != null && fi.Category.Id.Value == (long)BuiltInCategory.OST_StructuralFraming;
        }
        public bool AllowReference(Reference reference, XYZ position)
        {
            return false;
        }
    }

    public class ColumnSelectionFilter : ISelectionFilter
    {
        public bool AllowElement(Element elem)
        {
            return elem is FamilyInstance fi && fi.Category != null && fi.Category.Id.Value == (long)BuiltInCategory.OST_StructuralColumns;
        }
        public bool AllowReference(Reference reference, XYZ position)
        {
            return false;
        }
    }
}