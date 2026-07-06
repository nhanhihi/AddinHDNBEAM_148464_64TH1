using AddinHDNBeam_148464_64TH1.Models;
using System.IO;
using System.Text.Json;

namespace AddinHDNBeam_148464_64TH1.Services
{
    public static class ProjectStorageService
    {
        public static string SaveProject(ProjectData data)
        {
            string projectFolder = Path.Combine(data.ProjectFolder, data.ProjectName);

            if (!Directory.Exists(projectFolder))
                Directory.CreateDirectory(projectFolder);

            string filePath = Path.Combine(projectFolder, "ProjectData.json");

            string json = JsonSerializer.Serialize(
                data,
                new JsonSerializerOptions
                {
                    WriteIndented = true
                });

            File.WriteAllText(filePath, json);

            return filePath;
        }

        public static ProjectData LoadProject(string filePath)
        {
            string json = File.ReadAllText(filePath);

            ProjectData? data =
                JsonSerializer.Deserialize<ProjectData>(json);

            return data ?? new ProjectData();
        }
    }
}