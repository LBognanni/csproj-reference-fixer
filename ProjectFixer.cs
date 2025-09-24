using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;

namespace ReferenceFixer
{
    public class FixResult
    {
        public string ProjectPath { get; set; } = string.Empty;
        public string ProjectName { get; set; } = string.Empty;
        public List<PackageReference> RemovedPackages { get; set; } = new();
        public bool Success { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;
        public string BackupPath { get; set; } = string.Empty;
    }

    public class ProjectFixer
    {
        public List<FixResult> FixRedundantReferences(ProjectAnalysis analysis, bool createBackup = true)
        {
            var results = new List<FixResult>();

            // Group redundant references by project
            var projectGroups = analysis.RedundantReferences
                .GroupBy(r => r.Project.FilePath)
                .ToList();

            foreach (var projectGroup in projectGroups)
            {
                var project = projectGroup.First().Project;
                var redundantPackages = projectGroup.Select(r => r.Package).ToList();

                var result = FixProject(project, redundantPackages, createBackup);
                results.Add(result);
            }

            return results;
        }

        private FixResult FixProject(ProjectInfo project, List<PackageReference> redundantPackages, bool createBackup = true)
        {
            var result = new FixResult
            {
                ProjectPath = project.FilePath,
                ProjectName = project.Name
            };

            try
            {
                // Create backup if requested
                if (createBackup)
                {
                    result.BackupPath = CreateBackup(project.FilePath);
                }

                // Load and modify the project file
                var doc = XDocument.Load(project.FilePath);
                var removedPackages = new List<PackageReference>();

                // Find and remove redundant PackageReference elements
                var packageReferences = doc.Descendants("PackageReference").ToList();

                foreach (var packageRef in packageReferences)
                {
                    var includeName = packageRef.Attribute("Include")?.Value;
                    if (string.IsNullOrEmpty(includeName))
                        continue;

                    // Check if this package should be removed
                    var redundantPackage = redundantPackages.FirstOrDefault(p =>
                        p.Name.Equals(includeName, StringComparison.OrdinalIgnoreCase));

                    if (redundantPackage != null)
                    {
                        // Get version for logging
                        var version = packageRef.Attribute("Version")?.Value ??
                                     packageRef.Element("Version")?.Value ?? "Unknown";

                        removedPackages.Add(new PackageReference
                        {
                            Name = includeName,
                            Version = version
                        });

                        // Remove the element
                        packageRef.Remove();
                    }
                }

                // Clean up empty ItemGroup elements
                CleanupEmptyItemGroups(doc);

                // Save the modified project file without XML declaration
                var settings = new XmlWriterSettings
                {
                    OmitXmlDeclaration = true,
                    Indent = true,
                    IndentChars = "  "
                };

                using (var writer = XmlWriter.Create(project.FilePath, settings))
                {
                    doc.Save(writer);
                }

                result.RemovedPackages = removedPackages;
                result.Success = true;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.ErrorMessage = ex.Message;

                // If we created a backup and failed, restore it
                if (!string.IsNullOrEmpty(result.BackupPath) && File.Exists(result.BackupPath))
                {
                    try
                    {
                        File.Copy(result.BackupPath, project.FilePath, true);
                    }
                    catch (Exception restoreEx)
                    {
                        result.ErrorMessage += $" Failed to restore backup: {restoreEx.Message}";
                    }
                }
            }

            return result;
        }

        private string CreateBackup(string projectPath)
        {
            var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            var directory = Path.GetDirectoryName(projectPath) ?? "";
            var fileName = Path.GetFileNameWithoutExtension(projectPath);
            var extension = Path.GetExtension(projectPath);

            var backupPath = Path.Combine(directory, $"{fileName}.backup_{timestamp}{extension}");
            File.Copy(projectPath, backupPath);

            return backupPath;
        }

        private void CleanupEmptyItemGroups(XDocument doc)
        {
            var emptyItemGroups = doc.Descendants("ItemGroup")
                .Where(ig => !ig.HasElements)
                .ToList();

            foreach (var emptyGroup in emptyItemGroups)
            {
                emptyGroup.Remove();
            }
        }

        public void RestoreBackups(List<FixResult> fixResults)
        {
            foreach (var result in fixResults.Where(r => r.Success && !string.IsNullOrEmpty(r.BackupPath)))
            {
                try
                {
                    if (File.Exists(result.BackupPath))
                    {
                        File.Copy(result.BackupPath, result.ProjectPath, true);
                        Console.WriteLine($"Restored backup for {result.ProjectName}");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Failed to restore backup for {result.ProjectName}: {ex.Message}");
                }
            }
        }

        public void CleanupBackups(List<FixResult> fixResults)
        {
            foreach (var result in fixResults.Where(r => !string.IsNullOrEmpty(r.BackupPath)))
            {
                try
                {
                    if (File.Exists(result.BackupPath))
                    {
                        File.Delete(result.BackupPath);
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Warning: Could not delete backup file {result.BackupPath}: {ex.Message}");
                }
            }
        }
    }
}