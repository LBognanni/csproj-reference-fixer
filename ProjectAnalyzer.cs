using System;
using System.Collections.Generic;
using System.Linq;

namespace ReferenceFixer
{
    public class ProjectAnalyzer
    {
        private readonly ProjectParser _parser;

        public ProjectAnalyzer()
        {
            _parser = new ProjectParser();
        }

        public ProjectAnalysis AnalyzeProject(string rootProjectPath)
        {
            // Get all projects in the dependency tree
            var allProjects = _parser.GetAllReferencedProjects(rootProjectPath);
            var rootProject = allProjects.FirstOrDefault(p => p.Depth == 0);

            if (rootProject == null)
                throw new InvalidOperationException("Could not find root project");

            var analysis = new ProjectAnalysis
            {
                RootProject = rootProject,
                AllProjects = allProjects
            };

            // Build package-to-projects mapping
            BuildPackageMapping(analysis);

            // Find redundant references
            FindRedundantReferences(analysis);

            return analysis;
        }

        private void BuildPackageMapping(ProjectAnalysis analysis)
        {
            foreach (var project in analysis.AllProjects)
            {
                foreach (var package in project.PackageReferences)
                {
                    if (!analysis.PackageToProjects.ContainsKey(package.Name))
                        analysis.PackageToProjects[package.Name] = new List<ProjectInfo>();

                    analysis.PackageToProjects[package.Name].Add(project);
                }
            }
        }

        private void FindRedundantReferences(ProjectAnalysis analysis)
        {
            // For each project (except leaves), check if its package references are redundant
            var projectsByPath = analysis.AllProjects.ToDictionary(p => p.FilePath);

            foreach (var project in analysis.AllProjects)
            {
                // Get all projects that this project transitively references
                var referencedProjects = GetAllTransitiveReferences(project, projectsByPath);

                foreach (var package in project.PackageReferences)
                {
                    // Skip packages with PrivateAssets - these should not be considered redundant
                    if (package.HasPrivateAssets)
                    {
                        continue;
                    }

                    // Check if any referenced project already has this package
                    var projectsWithPackage = referencedProjects
                        .Where(rp => rp.PackageReferences.Any(pr =>
                            pr.Name.Equals(package.Name, StringComparison.OrdinalIgnoreCase)))
                        .ToList();

                    if (projectsWithPackage.Any())
                    {
                        // Find the project at the lowest level (highest depth) that has this package
                        var lowestLevelProject = projectsWithPackage
                            .OrderByDescending(p => p.Depth)
                            .First();

                        var redundantRef = new RedundantReference
                        {
                            Project = project,
                            Package = package,
                            AvailableFrom = lowestLevelProject,
                            Reason = $"Package '{package.Name}' is already referenced by '{lowestLevelProject.Name}' at depth {lowestLevelProject.Depth}"
                        };

                        analysis.RedundantReferences.Add(redundantRef);
                    }
                }
            }
        }

        private List<ProjectInfo> GetAllTransitiveReferences(ProjectInfo project, Dictionary<string, ProjectInfo> projectsByPath)
        {
            var visited = new HashSet<string>();
            var references = new List<ProjectInfo>();

            CollectTransitiveReferences(project, projectsByPath, references, visited);

            return references;
        }

        private void CollectTransitiveReferences(ProjectInfo project, Dictionary<string, ProjectInfo> projectsByPath,
                                               List<ProjectInfo> references, HashSet<string> visited)
        {
            foreach (var refPath in project.ProjectReferences)
            {
                if (visited.Contains(refPath) || !projectsByPath.ContainsKey(refPath))
                    continue;

                visited.Add(refPath);
                var referencedProject = projectsByPath[refPath];
                references.Add(referencedProject);

                // Recursively collect references
                CollectTransitiveReferences(referencedProject, projectsByPath, references, visited);
            }
        }
    }
}