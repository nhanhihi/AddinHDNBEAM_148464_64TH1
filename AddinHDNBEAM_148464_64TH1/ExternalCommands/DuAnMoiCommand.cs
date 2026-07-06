using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using AddinHDNBeam_148464_64TH1.Views;
using AddinHDNBeam_148464_64TH1.Models;
using AddinHDNBeam_148464_64TH1.Services;

namespace AddinHDNBeam_148464_64TH1.ExternalCommands
{
    [Transaction(TransactionMode.Manual)]
    public class DuAnMoiCommand : IExternalCommand
    {
        public Result Execute(
            ExternalCommandData commandData,
            ref string message,
            ElementSet elements)
        {
            NewProjectWindow window = new NewProjectWindow();

            bool? result = window.ShowDialog();

            if (result != true)
            {
                return Result.Cancelled;
            }

            ProjectData project = new ProjectData
            {
                ProjectName = window.ProjectName,
                ProjectFolder = window.ProjectFolder,
                AccessFilePath = window.AccessFilePath,
                LengthUnit = window.LengthUnit,
                ForceUnit = window.ForceUnit,
                ConcreteGrade = window.ConcreteGrade,
                SteelGrade = window.SteelGrade
            };

            string savedFile = ProjectStorageService.SaveProject(project);

            System.Windows.MessageBox.Show(
                "Đã lưu thông tin mô hình:\n" + savedFile,
                "HDNBEAM");

            DungMoHinhWindow dungMoHinhWindow =
                new DungMoHinhWindow(
                    commandData.Application.ActiveUIDocument,
                    project.AccessFilePath);

            dungMoHinhWindow.ShowDialog();

            return Result.Succeeded;
        }
    }
}