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
        public List<VersionBump> BumpedPackages { get; set; } = new();
        public bool Success { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;
        public string BackupPath { get; set; } = string.Empty;
    }

    public class ProjectFixer
    {
        public List<FixResult> FixRedundantReferences(ProjectAnalysis analysis, bool createBackup = true, bool autoBump = false)
        {
            var results = new List<FixResult>();

            // Build version map for auto-bump
            Dictionary<string, string> highestVersions = new();
            if (autoBump)
            {
                foreach (var kvp in analysis.PackageToProjects)
                {
                    var versions = kvp.Value.SelectMany(p => p.PackageReferences)
                        .Where(pr => pr.Name.Equals(kvp.Key, StringComparison.OrdinalIgnoreCase))
                        .Select(pr => pr.Version)
                        .ToList();

                    highestVersions[kvp.Key] = VersionHelper.GetHighestVersion(versions);
                }
            }

            // Determine which projects need fixing
            var projectsToFix = new HashSet<string>();

            // Add projects with redundant references
            foreach (var redundant in analysis.RedundantReferences)
            {
                projectsToFix.Add(redundant.Project.FilePath);
            }

            // Add projects that need version bumps (if auto-bump is enabled)
            if (autoBump)
            {
                foreach (var project in analysis.AllProjects)
                {
                    foreach (var package in project.PackageReferences)
                    {
                        if (highestVersions.ContainsKey(package.Name) &&
                            VersionHelper.IsHigherVersion(highestVersions[package.Name], package.Version))
                        {
                            projectsToFix.Add(project.FilePath);
                        }
                    }
                }
            }

            // Fix each project that needs changes
            foreach (var projectPath in projectsToFix)
            {
                var project = analysis.AllProjects.First(p => p.FilePath == projectPath);
                var redundantPackages = analysis.RedundantReferences
                    .Where(r => r.Project.FilePath == projectPath)
                    .Select(r => r.Package)
                    .ToList();

                var result = FixProject(project, redundantPackages, createBackup, autoBump, highestVersions);
                results.Add(result);
            }

            return results;
        }

        private FixResult FixProject(ProjectInfo project, List<PackageReference> redundantPackages, bool createBackup = true, bool autoBump = false, Dictionary<string, string>? highestVersions = null)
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
                var bumpedPackages = new List<VersionBump>();

                // Find and process PackageReference elements
                var packageReferences = doc.Descendants("PackageReference").ToList();

                foreach (var packageRef in packageReferences)
                {
                    var includeName = packageRef.Attribute("Include")?.Value;
                    if (string.IsNullOrEmpty(includeName))
                        continue;

                    var currentVersion = packageRef.Attribute("Version")?.Value ??
                                        packageRef.Element("Version")?.Value ?? "Unknown";

                    // Check if this package should be removed (redundant)
                    var redundantPackage = redundantPackages.FirstOrDefault(p =>
                        p.Name.Equals(includeName, StringComparison.OrdinalIgnoreCase));

                    if (redundantPackage != null)
                    {
                        removedPackages.Add(new PackageReference
                        {
                            Name = includeName,
                            Version = currentVersion
                        });

                        // Remove the element
                        packageRef.Remove();
                    }
                    // Check if this package should be version bumped
                    else if (autoBump && highestVersions != null &&
                            highestVersions.ContainsKey(includeName) &&
                            VersionHelper.IsHigherVersion(highestVersions[includeName], currentVersion))
                    {
                        var newVersion = highestVersions[includeName];

                        bumpedPackages.Add(new VersionBump
                        {
                            Project = project,
                            OldPackage = new PackageReference { Name = includeName, Version = currentVersion },
                            NewPackage = new PackageReference { Name = includeName, Version = newVersion },
                            Reason = $"Bumped to highest version found across all projects"
                        });

                        // Update the version
                        var versionAttr = packageRef.Attribute("Version");
                        var versionElement = packageRef.Element("Version");

                        if (versionAttr != null)
                        {
                            versionAttr.Value = newVersion;
                        }
                        else if (versionElement != null)
                        {
                            versionElement.Value = newVersion;
                        }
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
                result.BumpedPackages = bumpedPackages;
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