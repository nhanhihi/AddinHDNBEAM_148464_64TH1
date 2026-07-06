using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.Collections.Generic;
using System.Data;
using System.Data.Odbc;
using System.Globalization;
using System.Linq;
using System.Windows;


namespace AddinHDNBeam_148464_64TH1.Views
{
    public partial class DungMoHinhWindow : Window
    {
        private readonly string _accessFilePath;
        private readonly UIDocument _uidoc;

        private DataTable _gridXTable = new DataTable();
        private DataTable _gridYTable = new DataTable();
        private DataTable _levelTable = new DataTable();
        private DataTable _beamTable = new DataTable();
        private DataTable _columnTable = new DataTable();

        public DungMoHinhWindow(UIDocument uidoc, string accessFilePath)
        {
            InitializeComponent();

            _uidoc = uidoc;
            _accessFilePath = accessFilePath;

            LoadAccessData();
        }

        private void LoadAccessData()
        {
            try
            {
                string connectionString =
                    @"Driver={Microsoft Access Driver (*.mdb, *.accdb)};Dbq="
                    + _accessFilePath + ";";

                using OdbcConnection connection =
                    new OdbcConnection(connectionString);

                connection.Open();
               

                DataTable schema = connection.GetSchema("Tables");

                string[] tableNames = schema
                    .AsEnumerable()
                    .Select(r => r["TABLE_NAME"].ToString())
                    .Where(t => !string.IsNullOrWhiteSpace(t))
                    .Where(t => !t.StartsWith("MSys"))
                    .ToArray();
                string msg = "";

                

                _gridXTable = ReadFirstMatch(connection, tableNames, "Grid", "X");
                _gridYTable = ReadFirstMatch(connection, tableNames, "Grid", "Y");
                _levelTable = ReadFirstMatch(connection, tableNames, "Story", "Level", "Cao");
                _beamTable = ReadFirstMatch(connection, tableNames, "Beam", "Dầm", "Frame");
                _columnTable = ReadFirstMatch(connection, tableNames, "Column", "Cột");

                dgGridX.ItemsSource = _gridXTable.DefaultView;
                dgGridY.ItemsSource = _gridYTable.DefaultView;
                dgLevel.ItemsSource = _levelTable.DefaultView;
                dgBeam.ItemsSource = _beamTable.DefaultView;
                dgColumn.ItemsSource = _columnTable.DefaultView;
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show(
                    "Lỗi đọc file Access bằng ODBC:\n" + ex.Message,
                    "HDNBEAM");
            }
        }
        

        private DataTable ReadFirstMatch(
            OdbcConnection connection,
            string[] tableNames,
            params string[] keywords)
        {
            string tableName = tableNames
                .FirstOrDefault(t => keywords.All(k =>
                    t.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0));

            if (tableName == null)
            {
                tableName = tableNames
                    .FirstOrDefault(t => keywords.Any(k =>
                        t.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0));
            }

            if (tableName == null)
            {
                return new DataTable();
            }

            string sql = $"SELECT * FROM [{tableName}]";

            using OdbcDataAdapter adapter =
                new OdbcDataAdapter(sql, connection);

            DataTable dataTable = new DataTable();
            adapter.Fill(dataTable);

            return dataTable;
        }

        private void BtnDungMoHinh_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Document doc = _uidoc.Document;

                string connectionString =
                    @"Driver={Microsoft Access Driver (*.mdb, *.accdb)};Dbq="
                    + _accessFilePath + ";";

                using OdbcConnection connection = new OdbcConnection(connectionString);
                connection.Open();

                DataTable pointTable = ReadTable(connection, "Point Object Connectivity");
                DataTable beamTable = ReadTable(connection, "Beam Object Connectivity");
                DataTable columnTable = ReadTable(connection, "Column Object Connectivity");

                Dictionary<string, XYZ> points = ReadEtabsPoints(pointTable);

                using (Transaction trans = new Transaction(doc, "HDNBeam - Dựng mô hình ETABS"))
                {
                    trans.Start();

                    FamilySymbol beamType = GetConcreteBeamSymbol(doc);
                    FamilySymbol columnType = GetConcreteColumnSymbol(doc);

                    if (beamType == null || columnType == null)
                    {
                        System.Windows.MessageBox.Show("Không tìm thấy family dầm/cột bê tông.", "HDNBEAM");
                        trans.RollBack();
                        return;
                    }

                    if (!beamType.IsActive) beamType.Activate();
                    if (!columnType.IsActive) columnType.Activate();

                    doc.Regenerate();

                    CreateLevelsFromPoints(doc, points);
                    CreateGridsFromPoints(doc, points);
                    CreateEtabsColumns(doc, columnType, columnTable, points);
                    CreateEtabsBeams(doc, beamType, beamTable, points);

                    trans.Commit();
                }

                System.Windows.MessageBox.Show("Dựng mô hình ETABS hoàn thành.", "HDNBEAM");

                // Tự động đóng cửa sổ sau khi dựng xong
                this.Close();
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show("Lỗi dựng mô hình:\n" + ex.Message, "HDNBEAM");
            }
        }
        private Dictionary<string, XYZ> ReadEtabsPoints(DataTable pointTable)
        {
            Dictionary<string, XYZ> points = new Dictionary<string, XYZ>();

            foreach (DataRow row in pointTable.Rows)
            {
                string name = row["UniqueName"]?.ToString();

                if (string.IsNullOrWhiteSpace(name))
                    continue;

                double x = ToDouble(row["X"]);
                double y = ToDouble(row["Y"]);
                double z = ToDouble(row["Z"]);

                points[name] = ToXyzMeter(x, y, z);
            }

            return points;
        }

        private void CreateLevelsFromPoints(Document doc, Dictionary<string, XYZ> points)
        {
            List<double> zs = points.Values
                .Select(p => Math.Round(p.Z, 6))
                .Distinct()
                .OrderBy(z => z)
                .ToList();

            int index = 1;

            foreach (double zFeet in zs)
            {
                string levelName = "ETABS Level " + index;

                bool exists = new FilteredElementCollector(doc)
                    .OfClass(typeof(Level))
                    .Cast<Level>()
                    .Any(l => Math.Abs(l.Elevation - zFeet) < 0.001);

                if (!exists)
                {
                    Level level = Level.Create(doc, zFeet);
                    try
                    {
                        level.Name = SafeRevitName(levelName);
                    }
                    catch
                    {
                    }
                }

                index++;
            }
        }

        private Level GetNearestLevel(Document doc, double zFeet)
        {
            return new FilteredElementCollector(doc)
                .OfClass(typeof(Level))
                .Cast<Level>()
                .OrderBy(l => Math.Abs(l.Elevation - zFeet))
                .FirstOrDefault();
        }

        private void CreateEtabsColumns(
            Document doc,
            FamilySymbol columnType,
            DataTable columnTable,
            Dictionary<string, XYZ> points)
        {
            foreach (DataRow row in columnTable.Rows)
            {
                string ptI = row["UniquePtI"]?.ToString();
                string ptJ = row["UniquePtJ"]?.ToString();

                if (string.IsNullOrWhiteSpace(ptI) || string.IsNullOrWhiteSpace(ptJ))
                    continue;

                if (!points.ContainsKey(ptI) || !points.ContainsKey(ptJ))
                    continue;

                XYZ p1 = points[ptI];
                XYZ p2 = points[ptJ];

                XYZ basePoint = p1.Z <= p2.Z ? p1 : p2;
                XYZ topPoint = p1.Z > p2.Z ? p1 : p2;

                Level baseLevel = GetNearestLevel(doc, basePoint.Z);
                Level topLevel = GetNearestLevel(doc, topPoint.Z);

                if (baseLevel == null || topLevel == null)
                    continue;

                FamilyInstance column = doc.Create.NewFamilyInstance(
                    new XYZ(basePoint.X, basePoint.Y, baseLevel.Elevation),
                    columnType,
                    baseLevel,
                    StructuralType.Column);

                column.get_Parameter(BuiltInParameter.FAMILY_BASE_LEVEL_PARAM)?.Set(baseLevel.Id);
                column.get_Parameter(BuiltInParameter.FAMILY_TOP_LEVEL_PARAM)?.Set(topLevel.Id);
                column.get_Parameter(BuiltInParameter.FAMILY_BASE_LEVEL_OFFSET_PARAM)?.Set(basePoint.Z - baseLevel.Elevation);
                column.get_Parameter(BuiltInParameter.FAMILY_TOP_LEVEL_OFFSET_PARAM)?.Set(topPoint.Z - topLevel.Elevation);
            }
        }

        private void CreateEtabsBeams(
            Document doc,
            FamilySymbol beamType,
            DataTable beamTable,
            Dictionary<string, XYZ> points)
        {
            foreach (DataRow row in beamTable.Rows)
            {
                string ptI = row["UniquePtI"]?.ToString();
                string ptJ = row["UniquePtJ"]?.ToString();

                if (string.IsNullOrWhiteSpace(ptI) || string.IsNullOrWhiteSpace(ptJ))
                    continue;

                if (!points.ContainsKey(ptI) || !points.ContainsKey(ptJ))
                    continue;

                XYZ p1 = points[ptI];
                XYZ p2 = points[ptJ];

                if (p1.DistanceTo(p2) < 0.001)
                    continue;

                Level level = GetNearestLevel(doc, (p1.Z + p2.Z) / 2.0);

                if (level == null)
                    continue;

                Line line = Line.CreateBound(p1, p2);

                doc.Create.NewFamilyInstance(
                    line,
                    beamType,
                    level,
                    StructuralType.Beam);
            }
        }

        private DataTable FindPointCoordinateTable(
    OdbcConnection connection,
    string[] tableNames)
        {
            foreach (string tableName in tableNames)
            {
                DataTable table = ReadTable(connection, tableName);

                if (table.Columns.Count == 0)
                    continue;

                string cols = "";

                foreach (DataColumn c in table.Columns)
                {
                    cols += c.ColumnName + "\r\n";
                }

                if (
    cols.Contains("GlobalX") ||
    cols.Contains("GlobalY") ||
    cols.Contains("GlobalZ") ||

    cols.Contains("CoordX") ||
    cols.Contains("CoordY") ||
    cols.Contains("CoordZ") ||

    cols.Contains("X Coordinate") ||
    cols.Contains("Y Coordinate") ||
    cols.Contains("Z Coordinate")
)
                {
                    System.Windows.MessageBox.Show(
                        tableName + "\r\n\r\n" + cols,
                        "Possible Point Table");
                }
            }

            return new DataTable();
        }

        private DataTable ReadTable(OdbcConnection connection, string tableName)
        {
            using OdbcDataAdapter adapter =
                new OdbcDataAdapter($"SELECT * FROM [{tableName}]", connection);

            DataTable table = new DataTable();
            adapter.Fill(table);
            return table;
        }

        private Dictionary<string, XYZ> ReadPoints(DataTable pointTable)
        {
            Dictionary<string, XYZ> points = new Dictionary<string, XYZ>();

            string nameCol = FindColumn(pointTable, "UniqueName", "Point", "Label", "Name");
            string xCol = FindColumn(pointTable, "X", "GlobalX", "CoordX");
            string yCol = FindColumn(pointTable, "Y", "GlobalY", "CoordY");
            string zCol = FindColumn(pointTable, "Z", "GlobalZ", "CoordZ");

            foreach (DataRow row in pointTable.Rows)
            {
                string name = row[nameCol]?.ToString();

                if (string.IsNullOrWhiteSpace(name))
                    continue;

                double x = ToDouble(row[xCol]);
                double y = ToDouble(row[yCol]);
                double z = zCol == null ? 0 : ToDouble(row[zCol]);

                points[name] = ToXyzMeter(x, y, z);
            }

            return points;
        }

        private void CreateBeamsFromAccdb(
            Document doc,
            FamilySymbol beamType,
            Level level,
            DataTable beamTable,
            Dictionary<string, XYZ> points)
        {
            string startCol = FindColumn(beamTable, "PointBayI", "PointI", "I", "Start");
            string endCol = FindColumn(beamTable, "PointBayJ", "PointJ", "J", "End");

            if (startCol == null || endCol == null)
            {
                System.Windows.MessageBox.Show("Không tìm thấy cột PointBayI / PointBayJ trong bảng dầm.");
                return;
            }

            foreach (DataRow row in beamTable.Rows)
            {
                string p1Name = row[startCol]?.ToString();
                string p2Name = row[endCol]?.ToString();

                if (!points.ContainsKey(p1Name) || !points.ContainsKey(p2Name))
                    continue;

                XYZ p1 = points[p1Name];
                XYZ p2 = points[p2Name];

                if (p1.DistanceTo(p2) < 0.001)
                    continue;

                Line line = Line.CreateBound(p1, p2);

                doc.Create.NewFamilyInstance(
                    line,
                    beamType,
                    level,
                    StructuralType.Beam);
            }
        }

        private void CreateColumnsFromAccdb(
            Document doc,
            FamilySymbol columnType,
            Level baseLevel,
            Level topLevel,
            DataTable columnTable,
            Dictionary<string, XYZ> points)
        {
            string pointCol = FindColumn(columnTable, "PointBayI", "PointI", "Point", "I");

            if (pointCol == null)
            {
                System.Windows.MessageBox.Show("Không tìm thấy cột điểm trong bảng cột.");
                return;
            }

            foreach (DataRow row in columnTable.Rows)
            {
                string pointName = row[pointCol]?.ToString();

                if (!points.ContainsKey(pointName))
                    continue;

                XYZ p = points[pointName];

                FamilyInstance column = doc.Create.NewFamilyInstance(
                    p,
                    columnType,
                    baseLevel,
                    StructuralType.Column);

                column.get_Parameter(BuiltInParameter.FAMILY_BASE_LEVEL_PARAM)?.Set(baseLevel.Id);
                column.get_Parameter(BuiltInParameter.FAMILY_TOP_LEVEL_PARAM)?.Set(topLevel.Id);
            }
        }

        private void CreateGridsFromPoints(Document doc, Dictionary<string, XYZ> points)
        {
            List<double> xs = points.Values.Select(p => Math.Round(p.X, 6)).Distinct().OrderBy(x => x).ToList();
            List<double> ys = points.Values.Select(p => Math.Round(p.Y, 6)).Distinct().OrderBy(y => y).ToList();

            if (xs.Count == 0 || ys.Count == 0)
                return;

            double minX = xs.Min();
            double maxX = xs.Max();
            double minY = ys.Min();
            double maxY = ys.Max();

            int index = 1;
            foreach (double x in xs)
            {
                CreateGridIfNotExistsInternal(doc, index.ToString(), new XYZ(x, minY, 0), new XYZ(x, maxY, 0));
                index++;
            }

            char name = 'A';
            foreach (double y in ys)
            {
                CreateGridIfNotExistsInternal(doc, name.ToString(), new XYZ(minX, y, 0), new XYZ(maxX, y, 0));
                name++;
            }
        }

        private void CreateGridIfNotExistsInternal(Document doc, string name, XYZ p1, XYZ p2)
        {
            bool exists = new FilteredElementCollector(doc)
                .OfClass(typeof(Grid))
                .Cast<Grid>()
                .Any(g => g.Name == name);

            if (exists)
                return;

            if (p1.DistanceTo(p2) < 0.001)
                return;

            Grid grid = Grid.Create(doc, Line.CreateBound(p1, p2));
            try
            {
                grid.Name = SafeRevitName(name);
            }
            catch
            {
            }
        }
        private string SafeRevitName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return "HDN";

            string result = name;

            string[] invalidChars =
            {
        "\\", "/", ":", "{", "}", "[", "]",
        "|", ";", "<", ">", "?", "`", "~"
    };

            foreach (string c in invalidChars)
            {
                result = result.Replace(c, "_");
            }

            return result.Trim();
        }

        private string FindColumn(DataTable table, params string[] names)
        {
            foreach (DataColumn col in table.Columns)
            {
                foreach (string name in names)
                {
                    if (col.ColumnName.Equals(name, StringComparison.OrdinalIgnoreCase))
                        return col.ColumnName;

                    if (col.ColumnName.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0)
                        return col.ColumnName;
                }
            }

            return null;
        }

        private double ToDouble(object value)
        {
            if (value == null)
                return 0;

            string s = value.ToString().Replace(",", ".");

            double.TryParse(
                s,
                NumberStyles.Any,
                CultureInfo.InvariantCulture,
                out double result);

            return result;
        }

        private FamilySymbol GetConcreteBeamSymbol(Document doc)
        {
            FamilySymbol symbol = new FilteredElementCollector(doc)
                .OfCategory(BuiltInCategory.OST_StructuralFraming)
                .OfClass(typeof(FamilySymbol))
                .Cast<FamilySymbol>()
                .FirstOrDefault(x =>
                    x.FamilyName.Contains("Concrete") ||
                    x.FamilyName.Contains("Rectangular Beam") ||
                    x.Name.Contains("400 x 800") ||
                    x.Name.Contains("300 x 600"));

            return symbol;
        }

        private FamilySymbol GetConcreteColumnSymbol(Document doc)
        {
            FamilySymbol symbol = new FilteredElementCollector(doc)
                .OfCategory(BuiltInCategory.OST_StructuralColumns)
                .OfClass(typeof(FamilySymbol))
                .Cast<FamilySymbol>()
                .FirstOrDefault(x =>
                    x.FamilyName.Contains("Concrete") ||
                    x.FamilyName.Contains("Rectangular Column") ||
                    x.Name.Contains("400 x 400") ||
                    x.Name.Contains("300 x 300"));

            if (symbol != null)
                return symbol;

            return new FilteredElementCollector(doc)
                .OfCategory(BuiltInCategory.OST_StructuralColumns)
                .OfClass(typeof(FamilySymbol))
                .Cast<FamilySymbol>()
                .FirstOrDefault();
        }

        private void CreateDefaultGrids(Document doc)
        {
            CreateGridIfNotExists(doc, "1", 0, 0, 0, 8);
            CreateGridIfNotExists(doc, "2", 3.9, 0, 3.9, 8);
            CreateGridIfNotExists(doc, "3", 7.8, 0, 7.8, 8);
            CreateGridIfNotExists(doc, "4", 11.7, 0, 11.7, 8);

            CreateGridIfNotExists(doc, "A", 0, 0, 11.7, 0);
            CreateGridIfNotExists(doc, "B", 0, 4, 11.7, 4);
            CreateGridIfNotExists(doc, "C", 0, 8, 11.7, 8);
        }

        private Level GetOrCreateLevel(Document doc, string name, double elevationMeter)
        {
            Level existing = new FilteredElementCollector(doc)
                .OfClass(typeof(Level))
                .Cast<Level>()
                .FirstOrDefault(x => x.Name == name);

            if (existing != null)
                return existing;

            double elevationFeet = UnitUtils.ConvertToInternalUnits(elevationMeter, UnitTypeId.Meters);

            Level level = Level.Create(doc, elevationFeet);
            level.Name = name;

            return level;
        }

        private void CreateGridIfNotExists(
            Document doc,
            string name,
            double x1Meter,
            double y1Meter,
            double x2Meter,
            double y2Meter)
        {
            bool exists = new FilteredElementCollector(doc)
                .OfClass(typeof(Grid))
                .Cast<Grid>()
                .Any(g => g.Name == name);

            if (exists)
                return;

            XYZ p1 = ToXyzMeter(x1Meter, y1Meter, 0);
            XYZ p2 = ToXyzMeter(x2Meter, y2Meter, 0);

            Line line = Line.CreateBound(p1, p2);
            Grid grid = Grid.Create(doc, line);
            grid.Name = name;
        }

        private FamilySymbol GetFirstFamilySymbol(Document doc, BuiltInCategory category)
        {
            return new FilteredElementCollector(doc)
                .OfCategory(category)
                .OfClass(typeof(FamilySymbol))
                .Cast<FamilySymbol>()
                .FirstOrDefault();
        }

        private void CreateColumn(
            Document doc,
            FamilySymbol columnType,
            Level baseLevel,
            Level topLevel,
            double xMeter,
            double yMeter)
        {
            XYZ point = ToXyzMeter(xMeter, yMeter, 0);

            FamilyInstance column = doc.Create.NewFamilyInstance(
                point,
                columnType,
                baseLevel,
                StructuralType.Column);

            column.get_Parameter(BuiltInParameter.FAMILY_BASE_LEVEL_PARAM)?.Set(baseLevel.Id);
            column.get_Parameter(BuiltInParameter.FAMILY_TOP_LEVEL_PARAM)?.Set(topLevel.Id);
        }

        private void CreateBeam(
            Document doc,
            FamilySymbol beamType,
            Level level,
            double x1Meter,
            double y1Meter,
            double x2Meter,
            double y2Meter,
            double zMeter)
        {
            XYZ p1 = ToXyzMeter(x1Meter, y1Meter, zMeter);
            XYZ p2 = ToXyzMeter(x2Meter, y2Meter, zMeter);

            Line line = Line.CreateBound(p1, p2);

            doc.Create.NewFamilyInstance(
                line,
                beamType,
                level,
                StructuralType.Beam);
        }
        private void DataGrid_AutoGeneratingColumn(
    object sender,
    System.Windows.Controls.DataGridAutoGeneratingColumnEventArgs e)
        {
            switch (e.PropertyName)
            {
                case "Story":
                    e.Column.Header = "Tầng";
                    break;
                case "Label":
                    e.Column.Header = "Tên";
                    break;
                case "UniqueName":
                case "Unique Name":
                    e.Column.Header = "Mã đối tượng";
                    break;
                case "Angle":
                    e.Column.Header = "Góc";
                    break;
                case "GUID":
                    e.Column.Header = "Mã GUID";
                    break;
                case "PointBayI":
                case "UniquePtI":
                    e.Column.Header = "Điểm đầu";
                    break;
                case "PointBayJ":
                case "UniquePtJ":
                    e.Column.Header = "Điểm cuối";
                    break;
                case "BeamBay":
                    e.Column.Header = "Tên dầm";
                    break;
                case "ColumnBay":
                    e.Column.Header = "Tên cột";
                    break;
                case "Length":
                    e.Column.Header = "Chiều dài";
                    break;
                case "Name":
                    e.Column.Header = "Tên tầng";
                    break;
                case "Height":
                    e.Column.Header = "Chiều cao";
                    break;
                case "Ordinate":
                    e.Column.Header = "Tọa độ";
                    break;
                case "Grid Line Type":
                    e.Column.Header = "Loại lưới";
                    break;
                case "ID":
                    e.Column.Header = "Tên trục";
                    break;
            }
        }

        private XYZ ToXyzMeter(double xMeter, double yMeter, double zMeter)
        {
            return new XYZ(
                UnitUtils.ConvertToInternalUnits(xMeter, UnitTypeId.Meters),
                UnitUtils.ConvertToInternalUnits(yMeter, UnitTypeId.Meters),
                UnitUtils.ConvertToInternalUnits(zMeter, UnitTypeId.Meters));
        }
    }
}