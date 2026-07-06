using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using AddinHDNBeam_148464_64TH1.Models;
using AddinHDNBeam_148464_64TH1.Services;
using AddinHDNBeam_148464_64TH1.Views;


namespace AddinHDNBeam_148464_64TH1.ExternalCommands
{
    [Transaction(TransactionMode.Manual)]
    public class MoDuAnCommand : IExternalCommand
    {
        public Result Execute(
            ExternalCommandData commandData,
            ref string message,
            ElementSet elements)
        {
            System.Windows.Forms.OpenFileDialog dialog =
    new System.Windows.Forms.OpenFileDialog
    {
                Title = "Mở dự án HDNBEAM",
                Filter = "HDNBEAM Project (*.json)|*.json",
                Multiselect = false
            };

            if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK)
            {
                return Result.Cancelled;
            }

            ProjectData project =
                ProjectStorageService.LoadProject(dialog.FileName);

            System.Windows.MessageBox.Show(
                "Đã mở dự án:\n" +
                project.ProjectName + "\n\n" +
                "File ETABS:\n" +
                project.AccessFilePath,
                "HDNBEAM");

            DungMoHinhWindow window =
                new DungMoHinhWindow(
                    commandData.Application.ActiveUIDocument,
                    project.AccessFilePath);

            window.ShowDialog();

            return Result.Succeeded;
        }
    }
}