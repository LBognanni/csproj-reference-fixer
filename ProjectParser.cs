using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace ReferenceFixer
{
    public class ProjectParser
    {
        public ProjectInfo ParseProject(string csprojPath)
        {
            if (!File.Exists(csprojPath))
                throw new FileNotFoundException($"Project file not found: {csprojPath}");

            var doc = XDocument.Load(csprojPath);
            var projectInfo = new ProjectInfo
            {
                FilePath = Path.GetFullPath(csprojPath),
                Name = Path.GetFileNameWithoutExtension(csprojPath)
            };

            // Parse package references
            var packageRefs = doc.Descendants("PackageReference");
            foreach (var packageRef in packageRefs)
            {
                var include = packageRef.Attribute("Include")?.Value;
                var version = packageRef.Attribute("Version")?.Value ??
                             packageRef.Element("Version")?.Value ?? "Unknown";

                if (!string.IsNullOrEmpty(include))
                {
                    // Check for PrivateAssets attribute or element
                    bool hasPrivateAssets = HasPrivateAssets(packageRef);

                    projectInfo.PackageReferences.Add(new PackageReference
                    {
                        Name = include,
                        Version = version,
                        HasPrivateAssets = hasPrivateAssets
                    });
                }
            }

            // Parse project references
            var projectRefs = doc.Descendants("ProjectReference");
            foreach (var projectRef in projectRefs)
            {
                var include = projectRef.Attribute("Include")?.Value;
                if (!string.IsNullOrEmpty(include))
                {
                    // Convert relative path to absolute path
                    var projectDir = Path.GetDirectoryName(csprojPath) ?? "";
                    var referencedProjectPath = Path.GetFullPath(Path.Combine(projectDir, include));
                    projectInfo.ProjectReferences.Add(referencedProjectPath);
                }
            }

            return projectInfo;
        }

        public List<ProjectInfo> GetAllReferencedProjects(string rootProjectPath)
        {
            var visited = new HashSet<string>();
            var projects = new List<ProjectInfo>();

            TraverseProjects(rootProjectPath, projects, visited, 0);

            return projects;
        }

        private void TraverseProjects(string projectPath, List<ProjectInfo> projects,
                                    HashSet<string> visited, int depth)
        {
            var fullPath = Path.GetFullPath(projectPath);
            if (visited.Contains(fullPath))
                return;

            visited.Add(fullPath);

            try
            {
                var projectInfo = ParseProject(fullPath);
                projectInfo.Depth = depth;
                projects.Add(projectInfo);

                // Recursively process project references
                foreach (var referencedProject in projectInfo.ProjectReferences)
                {
                    TraverseProjects(referencedProject, projects, visited, depth + 1);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Warning: Could not parse project {projectPath}: {ex.Message}");
            }
        }

        private bool HasPrivateAssets(XElement packageRef)
        {
            // Check for PrivateAssets attribute
            var privateAssetsAttr = packageRef.Attribute("PrivateAssets");
            if (privateAssetsAttr != null)
            {
                return true;
            }

            // Check for PrivateAssets child element
            var privateAssetsElement = packageRef.Element("PrivateAssets");
            if (privateAssetsElement != null)
            {
                return true;
            }

            return false;
        }
    }
}