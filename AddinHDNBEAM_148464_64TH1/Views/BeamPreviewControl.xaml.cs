using System.Windows;
using System.Windows.Controls;
using AddinHDNBeam_148464_64TH1.Models;
using System.Linq;

namespace AddinHDNBeam_148464_64TH1.Views
{
    public partial class BeamPreviewControl : System.Windows.Controls.UserControl
    {
        private string _mode = "MainBar";

        private int _topCount = 4;
        private int _topDia = 18;
        private int _bottomCount = 4;
        private int _bottomDia = 20;
        private int _topLayer = 1;
        private int _bottomLayer = 1;
        private int _sideLayer = 1;
        private int _sideDia = 10;

        private BeamObject _beamObj;
        private System.Collections.ObjectModel.ObservableCollection<AdditionalBarItem> _bottomBars;
        private System.Collections.ObjectModel.ObservableCollection<SupportBarItem> _supportBars;
        
        public int ActiveSpanIndex { get; set; } = 0;

        public BeamPreviewControl()
        {
            InitializeComponent();
            DrawMainBarPreview();
        }

        public void SetData(BeamObject beamObj, System.Collections.ObjectModel.ObservableCollection<AdditionalBarItem> bottomBars, System.Collections.ObjectModel.ObservableCollection<SupportBarItem> supportBars)
        {
            _beamObj = beamObj;
            _bottomBars = bottomBars;
            _supportBars = supportBars;
            Redraw();
        }

        public void SetMode(string mode)
        {
            _mode = mode;
            Redraw();
        }

        public void Refresh(
    int topLayer,
    int topCount,
    int topDia,
    int bottomLayer,
    int bottomCount,
    int bottomDia,
    int sideLayer,
    int sideDia)
        {
            _topLayer = topLayer;
            _topCount = topCount;
            _topDia = topDia;

            _bottomLayer = bottomLayer;
            _bottomCount = bottomCount;
            _bottomDia = bottomDia;

            _sideLayer = sideLayer;
            _sideDia = sideDia;

            Redraw();
        }

        private void SliderBeam_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            Redraw();
        }

        public void Redraw()
        {
            canvasPreview.Children.Clear();

            if (_mode == "MainBar") DrawMainBarPreview();
            else if (_mode == "Stirrup") DrawStirrupPreview();
            else if (_mode == "AdditionalTop") DrawAdditionalTopPreview();
            else if (_mode == "AdditionalBottom") DrawAdditionalBottomPreview();
            else if (_mode == "SecondaryBeam") DrawSecondaryBeamPreview();
            else if (_mode == "SpecialStirrup") DrawSpecialStirrupPreview();
            else DrawMainBarPreview();
        }

        private void DrawBaseBeam()
        {
            // Gối dầm 2 đầu (xám đậm)
            DrawRect(90, 45, 115, 90, _beamFill, _supportFill);
            DrawRect(835, 45, 115, 90, _beamFill, _supportFill);
            // Gối trung gian (xám đậm nhỏ)
            DrawRect(205, 55, 25, 70, System.Windows.Media.Brushes.White, _supportFill);
            DrawRect(465, 55, 35, 70, System.Windows.Media.Brushes.White, _supportFill);

            // Dầm chính (nền xám nhạt Material)
            DrawRect(205, 65, 630, 60, _beamFill, _beamStroke);

            DrawLine(155, 10, 155, 160, _dimColor, 1);
            DrawLine(480, 10, 480, 160, _dimColor, 1);
            DrawLine(915, 10, 915, 160, _dimColor, 1);

            DrawCircleText(155, 15, "0");
            DrawCircleText(480, 15, "1");
            DrawCircleText(915, 15, "2");

            DrawLine(95, 170, 1000, 170, _beamStroke, 1);
            DrawLine(160, 195, 920, 195, _beamStroke, 1);

            if (_beamObj != null && _beamObj.Spans.Count > 0)
            {
                int activeIdx = ActiveSpanIndex < _beamObj.Spans.Count ? ActiveSpanIndex : 0;
                var span = _beamObj.Spans[activeIdx];
                double clearL = span.ClearLength * 1000.0;
                
                var leftSup = _beamObj.Supports[activeIdx];
                var rightSup = _beamObj.Supports[activeIdx + 1];
                
                double leftW = leftSup.Width * 1000.0;
                double rightW = rightSup.Width * 1000.0;
                double totalL = clearL + leftW / 2.0 + rightW / 2.0;

                DrawText(leftW.ToString("F0"), 145, 172);
                DrawText(clearL.ToString("F0"), 515, 172);
                DrawText(rightW.ToString("F0"), 910, 172);
                DrawText(totalL.ToString("F0"), 525, 198);
            }
            else
            {
                DrawText("967", 145, 172);
                DrawText("5250", 515, 172);
                DrawText("1400", 910, 172);
                DrawText("6434", 525, 198);
            }
        }

        private void DrawMainBarPreview()
        {
            DrawBaseBeam();

            double topStartY = 70;
            double bottomStartY = 108;

            for (int i = 0; i < _topLayer; i++)
            {
                DrawLine(130, topStartY + i * 14, 900, topStartY + i * 14,
                    _rebarRed, 2);
            }

            for (int i = 0; i < _bottomLayer; i++)
            {
                DrawLine(130, bottomStartY + i * 14, 900, bottomStartY + i * 14,
                    _rebarRed, 2);
            }

            for (int i = 0; i < _sideLayer; i++)
            {
                DrawLine(130, 88 + i * 16, 900      , 88 + i * 16,
                    _rebarRed, 1.5);
            }

            DrawText($"Thép trên: {_topCount}Ø{_topDia}", 230, 35);
            DrawText($"Thép dưới: {_bottomCount}Ø{_bottomDia}", 230, 135);
            DrawText($"Thép giá: {_sideLayer} lớp Ø{_sideDia}", 500, 35);

            DrawSectionMainBar();
        }

        private void DrawStirrupPreview()
        {
            DrawBaseBeam();

            if (_beamObj != null && ActiveSpanIndex < _beamObj.Spans.Count)
            {
                var span = _beamObj.Spans[ActiveSpanIndex];
                double L = span.ClearLength;
                if (L > 0)
                {
                    double L1 = span.L1;
                    double L2 = span.L2;
                    double L3 = span.L3;

                    double S1 = span.S1 / 1000.0;
                    double S2 = span.S2 / 1000.0;
                    double S3 = span.S3 / 1000.0;

                    double scale = 630.0 / L;
                    double x0 = 205;
                    double x1 = x0 + L1 * scale;
                    double x2 = x1 + L2 * scale;
                    double x3 = 835;

                    // Vẽ dim kích thước L1, L2, L3 động phía trên dầm
                    double dimY = 32;
                    DrawLine(x0, dimY, x3, dimY, _dimColor, 1);
                    DrawLine(x0, dimY - 3, x0, dimY + 3, _dimColor, 1);
                    DrawLine(x1, dimY - 3, x1, dimY + 3, _dimColor, 1);
                    DrawLine(x2, dimY - 3, x2, dimY + 3, _dimColor, 1);
                    DrawLine(x3, dimY - 3, x3, dimY + 3, _dimColor, 1);

                    DrawText((L1 * 1000.0).ToString("F0"), (x0 + x1) / 2.0 - 12, dimY - 12);
                    DrawText((L2 * 1000.0).ToString("F0"), (x1 + x2) / 2.0 - 12, dimY - 12);
                    DrawText((L3 * 1000.0).ToString("F0"), (x2 + x3) / 2.0 - 12, dimY - 12);

                    // Vẽ các đường cốt đai màu đỏ theo phương dọc
                    double step1 = S1 * scale;
                    if (step1 < 3) step1 = 3;
                    for (double x = x0; x < x1; x += step1)
                    {
                        DrawLine(x, 65, x, 125, _rebarBlue, 1.5);
                    }

                    double step2 = S2 * scale;
                    if (step2 < 3) step2 = 3;
                    for (double x = x1; x < x2; x += step2)
                    {
                        DrawLine(x, 65, x, 125, _rebarBlue, 1.5);
                    }

                    double step3 = S3 * scale;
                    if (step3 < 3) step3 = 3;
                    for (double x = x2; x <= x3; x += step3)
                    {
                        DrawLine(x, 65, x, 125, _rebarBlue, 1.5);
                    }
                }
            }
            else
            {
                for (double x = 220; x <= 820; x += 18)
                {
                    DrawLine(x, 65, x, 125, _rebarBlue, 1.5);
                }
                DrawText("1310", 280, 45);
                DrawText("2630", 500, 45);
                DrawText("1310", 740, 45);
            }

            DrawSectionMainBar();
        }

        private void DrawAdditionalTopPreview()
        {
            DrawBaseBeam();

            if (_beamObj != null && _supportBars != null && _beamObj.Supports.Count > 0)
            {
                double leftFace = _beamObj.Supports.First().Position + (_beamObj.Supports.First().Width / 2.0);
                double rightFace = _beamObj.Supports.Last().Position - (_beamObj.Supports.Last().Width / 2.0);
                double clearLength = rightFace - leftFace;
                if (clearLength > 0)
                {
                    double scale = 630.0 / clearLength;

                    foreach (var item in _supportBars)
                    {
                        int supportIdx = 0;
                        try
                        {
                            string numStr = item.SupportName.Split(' ')[1];
                            supportIdx = int.Parse(numStr) - 1;
                        }
                        catch { continue; }

                        if (supportIdx >= 0 && supportIdx < _beamObj.Supports.Count)
                        {
                            double supportPos = _beamObj.Supports[supportIdx].Position;
                            double startPos = supportPos - (item.LeftLength / 1000.0);
                            double endPos = supportPos + (item.RightLength / 1000.0);

                            if (startPos < _beamObj.Supports.First().Position) startPos = _beamObj.Supports.First().Position;
                            if (endPos > _beamObj.Supports.Last().Position) endPos = _beamObj.Supports.Last().Position;

                            double xStart = 205 + (startPos - leftFace) * scale;
                            double xEnd = 205 + (endPos - leftFace) * scale;

                            double y = 65 + (item.Layer - 1) * 8;
                            DrawLine(xStart, y, xEnd, y, _rebarRed, 2);

                            double dimY = y + 10;
                            DrawLine(xStart, dimY, xEnd, dimY, _dimColor, 1);
                            DrawLine(xStart, dimY - 3, xStart, dimY + 3, _dimColor, 1);
                            DrawLine(xEnd, dimY - 3, xEnd, dimY + 3, _dimColor, 1);

                            double totalLen = item.LeftLength + item.RightLength;
                            DrawText(totalLen.ToString("F0"), (xStart + xEnd) / 2.0 - 15, dimY + 2);
                        }
                    }
                }
            }
            else
            {
                DrawLine(115, 65, 250, 65, _rebarRed, 2);
                DrawLine(310, 65, 520, 65, _rebarRed, 2);
                DrawLine(675, 65, 900, 65, _rebarRed, 2);
            }

            DrawSectionMainBar();
        }

        private void DrawAdditionalBottomPreview()
        {
            DrawBaseBeam();

            if (_beamObj != null && _bottomBars != null && _beamObj.Supports.Count > 0)
            {
                double leftFace = _beamObj.Supports.First().Position + (_beamObj.Supports.First().Width / 2.0);
                double rightFace = _beamObj.Supports.Last().Position - (_beamObj.Supports.Last().Width / 2.0);
                double clearLength = rightFace - leftFace;
                if (clearLength > 0)
                {
                    double scale = 630.0 / clearLength;

                    foreach (var item in _bottomBars)
                    {
                        int startIdx = 0;
                        int endIdx = 0;
                        try
                        {
                            startIdx = int.Parse(item.StartSpan.Replace("Nhịp ", "")) - 1;
                            endIdx = int.Parse(item.EndSpan.Replace("Nhịp ", "")) - 1;
                        }
                        catch { continue; }

                        if (startIdx >= 0 && endIdx >= startIdx && endIdx < _beamObj.Spans.Count)
                        {
                            double startPos = _beamObj.Supports[startIdx].Position + (_beamObj.Supports[startIdx].Width / 2.0) + (item.StartLength / 1000.0);
                            double endPos = _beamObj.Supports[endIdx + 1].Position - (_beamObj.Supports[endIdx + 1].Width / 2.0) - (item.EndLength / 1000.0);

                            double xStart = 205 + (startPos - leftFace) * scale;
                            double xEnd = 205 + (endPos - leftFace) * scale;

                            double y = 120 - (item.Layer - 1) * 8;
                            DrawLine(xStart, y, xEnd, y, _rebarRed, 2);

                            double dimY = y - 10;
                            DrawLine(xStart, dimY, xEnd, dimY, _dimColor, 1);
                            DrawLine(xStart, dimY - 3, xStart, dimY + 3, _dimColor, 1);
                            DrawLine(xEnd, dimY - 3, xEnd, dimY + 3, _dimColor, 1);

                            DrawText(item.TotalLength.ToString("F0"), (xStart + xEnd) / 2.0 - 15, dimY - 12);
                        }
                    }
                }
            }
            else
            {
                DrawLine(115, 120, 250, 120, _rebarRed, 2);
                DrawLine(310, 120, 520, 120, _rebarRed, 2);
                DrawLine(675, 120, 900, 120, _rebarRed, 2);
            }

            DrawSectionMainBar();
        }

        private void DrawSecondaryBeamPreview()
        {
            DrawBaseBeam();

            DrawLine(420, 65, 470, 120, _rebarBlue, 1.5);
            DrawLine(570, 65, 520, 120, _rebarBlue, 1.5);
            DrawLine(470, 120, 520, 120, _rebarBlue, 1.5);

            DrawText("Dầm phụ", 470, 35);

            DrawSectionMainBar();
        }

        private void DrawSpecialStirrupPreview()
        {
            DrawBaseBeam();

            DrawRect(420, 65, 100, 60, System.Windows.Media.Brushes.Transparent, _rebarBlue);

            for (double x = 430; x <= 510; x += 20)
            {
                DrawLine(x, 65, x, 125, _rebarBlue, 1.5);
            }

            DrawSectionSpecialStirrup();
        }

        private void DrawSectionMainBar()
        {
            double left = 955;
            double top = 35;

            DrawRect(left, top, 80, 120,
                System.Windows.Media.Brushes.White,
                _beamStroke);

            DrawRect(left + 10, top + 10, 60, 100,
                System.Windows.Media.Brushes.Transparent,
                _rebarRed);

            if (_topLayer == 2 && _topCount > 2)
            {
                int layer1Count = (_topCount + 1) / 2;
                int layer2Count = _topCount - layer1Count;
                DrawDotsInRow(layer1Count, left + 18, top + 18, 44);
                DrawDotsInRow(layer2Count, left + 18, top + 18 + 12, 44);
            }
            else
            {
                for (int layer = 0; layer < _topLayer; layer++)
                {
                    DrawDotsInRow(_topCount, left + 18, top + 18 + layer * 12, 44);
                }
            }

            if (_bottomLayer == 2 && _bottomCount > 2)
            {
                int layer1Count = (_bottomCount + 1) / 2;
                int layer2Count = _bottomCount - layer1Count;
                DrawDotsInRow(layer1Count, left + 18, top + 102, 44);
                DrawDotsInRow(layer2Count, left + 18, top + 102 - 12, 44);
            }
            else
            {
                for (int layer = 0; layer < _bottomLayer; layer++)
                {
                    DrawDotsInRow(_bottomCount, left + 18, top + 102 - layer * 12, 44);
                }
            }

            for (int layer = 0; layer < _sideLayer; layer++)
            {
                double y = top + 48 + layer * 22;

                DrawDot(left + 18, y);
                DrawDot(left + 56, y);

                DrawLine(left + 22, y + 3, left + 56, y + 3,
                    _rebarRed, 1.2);
            }

            DrawText($"{_topCount}Ø{_topDia}", left + 88, top + 12);
            DrawText($"{_bottomCount}Ø{_bottomDia}", left + 88, top + 95);
            DrawText($"Ø{_sideDia}", left + 88, top + 55);
        }

        private void DrawDotsInRow(int count, double startX, double y, double maxWidth)
        {
            if (count <= 1)
            {
                DrawDot(startX + maxWidth / 2, y);
                return;
            }

            double actualSpacing = maxWidth / (count - 1);

            for (int i = 0; i < count; i++)
            {
                DrawDot(startX + i * actualSpacing, y);
            }
        }

        private void DrawSectionSpecialStirrup()
        {
            double left = 955;
            double top = 35;

            DrawRect(left, top, 80, 120, System.Windows.Media.Brushes.White, _beamStroke);
            DrawRect(left + 10, top + 10, 60, 100, System.Windows.Media.Brushes.Transparent, _rebarBlue);

            DrawDotsInRow(_topCount, left + 20, top + 18, 13);
            DrawDotsInRow(_bottomCount, left + 20, top + 102, 13);

            DrawLine(left + 40, top + 10, left + 40, top + 110, _rebarBlue, 1.5);
        }


        // ========== CÁC HÀM VẼ CƠ BẢN (Material Color Palette) ==========
        private static readonly System.Windows.Media.Brush _beamFill = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(232, 234, 237)); // #E8EAED
        private static readonly System.Windows.Media.Brush _beamStroke = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(95, 99, 104));  // #5F6368
        private static readonly System.Windows.Media.Brush _supportFill = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(60, 64, 67));  // #3C4043
        private static readonly System.Windows.Media.Brush _dimColor = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(154, 160, 166));  // #9AA0A6
        private static readonly System.Windows.Media.Brush _rebarRed = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(234, 67, 53));    // #EA4335
        private static readonly System.Windows.Media.Brush _rebarBlue = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(26, 115, 232));  // #1A73E8
        private static readonly System.Windows.Media.Brush _textColor = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(32, 33, 36));    // #202124

        private void DrawRect(double x, double y, double w, double h,
            System.Windows.Media.Brush fill,
            System.Windows.Media.Brush stroke)
        {
            System.Windows.Shapes.Rectangle r = new System.Windows.Shapes.Rectangle
            {
                Width = w,
                Height = h,
                Fill = fill,
                Stroke = stroke,
                StrokeThickness = 1.2,
                RadiusX = 2,
                RadiusY = 2
            };

            Canvas.SetLeft(r, x);
            Canvas.SetTop(r, y);
            canvasPreview.Children.Add(r);
        }

        private void DrawLine(double x1, double y1, double x2, double y2,
            System.Windows.Media.Brush stroke,
            double thickness)
        {
            System.Windows.Shapes.Line l = new System.Windows.Shapes.Line
            {
                X1 = x1,
                Y1 = y1,
                X2 = x2,
                Y2 = y2,
                Stroke = stroke,
                StrokeThickness = thickness
            };

            canvasPreview.Children.Add(l);
        }

        private void DrawText(string text, double x, double y)
        {
            TextBlock tb = new TextBlock
            {
                Text = text,
                FontSize = 10.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = _textColor
            };

            Canvas.SetLeft(tb, x);
            Canvas.SetTop(tb, y);
            canvasPreview.Children.Add(tb);
        }

        private void DrawCircleText(double x, double y, string text)
        {
            System.Windows.Shapes.Ellipse e = new System.Windows.Shapes.Ellipse
            {
                Width = 20,
                Height = 20,
                Stroke = _beamStroke,
                StrokeThickness = 1.5,
                Fill = System.Windows.Media.Brushes.White
            };

            Canvas.SetLeft(e, x - 10);
            Canvas.SetTop(e, y - 10);
            canvasPreview.Children.Add(e);

            TextBlock tb = new TextBlock
            {
                Text = text,
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Foreground = _beamStroke
            };
            Canvas.SetLeft(tb, x - 4);
            Canvas.SetTop(tb, y - 8);
            canvasPreview.Children.Add(tb);
        }

        private void DrawDot(double x, double y)
        {
            System.Windows.Shapes.Ellipse e = new System.Windows.Shapes.Ellipse
            {
                Width = 7,
                Height = 7,
                Fill = _rebarRed,
                Stroke = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(180, 40, 30)),
                StrokeThickness = 0.8
            };

            Canvas.SetLeft(e, x);
            Canvas.SetTop(e, y);
            canvasPreview.Children.Add(e);
        }
    }
}