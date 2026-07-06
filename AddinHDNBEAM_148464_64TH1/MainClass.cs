using Autodesk.Revit.UI;
using System;
using System.IO;
using System.Reflection;
using System.Windows.Media.Imaging;

namespace AddinHDNBeam_148464_64TH1
{
    public class MainClass : IExternalApplication
    {
        public Result OnStartup(UIControlledApplication application)
        {
            string tabName = "HDNBEAM";
            string path = Assembly.GetExecutingAssembly().Location;

            try
            {
                application.CreateRibbonTab(tabName);
            }
            catch
            {
                // Nếu tab đã tồn tại thì bỏ qua
            }

            try
            {
                RibbonPanel panelDuAn = application.CreateRibbonPanel(tabName, "Dự Án");
                RibbonPanel panelTinhToan = application.CreateRibbonPanel(tabName, "Tính Toán");
                RibbonPanel panelBanVe = application.CreateRibbonPanel(tabName, "Thể hiện bản vẽ");
                RibbonPanel panelThongTin = application.CreateRibbonPanel(tabName, "Thông tin");

                AddButton(
                    panelDuAn,
                    "cmdDuAnMoi",
                    "Dự án\nmới",
                    path,
                    "AddinHDNBeam_148464_64TH1.ExternalCommands.DuAnMoiCommand",
                    "newproject.png");

                AddButton(
                    panelDuAn,
                    "cmdMoDuAn",
                    "Mở dự\nán",
                    path,
                    "AddinHDNBeam_148464_64TH1.ExternalCommands.MoDuAnCommand",
                    "openproject.png");

                AddButton(
                    panelDuAn,
                    "cmdLuuDuAn",
                    "Lưu dự\nán",
                    path,
                    "AddinHDNBeam_148464_64TH1.ExternalCommands.LuuDuAnCommand",
                    "saveproject.png");

                AddButton(
                    panelTinhToan,
                    "cmdTinhToan",
                    "Tính toán\ncốt thép",
                    path,
                    "AddinHDNBeam_148464_64TH1.ExternalCommands.TinhToanCotThepCommand",
                    "tinhtoan.png");

                AddButton(
                    panelBanVe,
                    "cmdMatCat",
                    "Tạo mặt cắt",
                    path,
                    "AddinHDNBeam_148464_64TH1.ExternalCommands.TaoMatCatCommand",
                    "matcat.png");

                AddButton(
                    panelBanVe,
                    "cmdBanVe2D",
                    "Tạo bản vẽ\n2D",
                    path,
                    "AddinHDNBeam_148464_64TH1.ExternalCommands.TaoBanVe2DCommand",
                    "banve.png");

                AddButton(
                    panelThongTin,
                    "cmdThongTin",
                    "Thông tin\n dự án",
                    path,
                    "AddinHDNBeam_148464_64TH1.ExternalCommands.ThongTinDuAnCommand",
                    "info.png");
            }
            catch (Exception ex)
            {
                Autodesk.Revit.UI.TaskDialog.Show("HDNBEAM - Lỗi", ex.Message);
                return Result.Failed;
            }

            return Result.Succeeded;
        }

        private void AddButton(
            RibbonPanel panel,
            string name,
            string text,
            string path,
            string className,
            string imageName)
        {
            PushButtonData data = new PushButtonData(
                name,
                text,
                path,
                className);

            PushButton button = panel.AddItem(data) as PushButton;

            if (button == null)
            {
                return;
            }

            button.ToolTip = text.Replace("\n", " ");

            string folder = Path.GetDirectoryName(path);

            if (folder == null)
            {
                return;
            }

            string imagePath = Path.Combine(folder, "Assets", imageName);

            if (File.Exists(imagePath))
            {
                BitmapImage bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(imagePath, UriKind.Absolute);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.EndInit();

                button.LargeImage = bitmap;
            }
        }

        public Result OnShutdown(UIControlledApplication application)
        {
            return Result.Succeeded;
        }
    }
}