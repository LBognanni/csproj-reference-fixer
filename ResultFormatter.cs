using System;
using System.Linq;

namespace ReferenceFixer
{
    public class ResultFormatter
    {
        public void PrintAnalysis(ProjectAnalysis analysis)
        {
            Console.WriteLine("=== Project Reference Analysis ===");
            Console.WriteLine($"Root Project: {analysis.RootProject.Name}");
            Console.WriteLine($"Total Projects: {analysis.AllProjects.Count}");
            Console.WriteLine();

            // Show project hierarchy
            PrintProjectHierarchy(analysis);

            // Show package distribution
            PrintPackageDistribution(analysis);

            // Show redundant references
            PrintRedundantReferences(analysis);

            // Show cleanup recommendations
            PrintCleanupRecommendations(analysis);
        }

        private void PrintProjectHierarchy(ProjectAnalysis analysis)
        {
            Console.WriteLine("=== Project Hierarchy ===");
            var projectsByDepth = analysis.AllProjects
                .OrderBy(p => p.Depth)
                .ThenBy(p => p.Name)
                .GroupBy(p => p.Depth);

            foreach (var depthGroup in projectsByDepth)
            {
                Console.WriteLine($"Depth {depthGroup.Key}:");
                foreach (var project in depthGroup)
                {
                    var indent = new string(' ', (depthGroup.Key + 1) * 2);
                    Console.WriteLine($"{indent}- {project.Name} ({project.PackageReferences.Count} packages)");
                }
            }
            Console.WriteLine();
        }

        private void PrintPackageDistribution(ProjectAnalysis analysis)
        {
            Console.WriteLine("=== Package Distribution ===");
            foreach (var kvp in analysis.PackageToProjects.OrderBy(x => x.Key))
            {
                Console.WriteLine($"Package: {kvp.Key}");
                foreach (var project in kvp.Value.OrderBy(p => p.Depth))
                {
                    var package = project.PackageReferences.First(pr =>
                        pr.Name.Equals(kvp.Key, StringComparison.OrdinalIgnoreCase));
                    var indent = new string(' ', 2);
                    Console.WriteLine($"{indent}- {project.Name} (v{package.Version}) [Depth: {project.Depth}]");
                }
                Console.WriteLine();
            }
        }

        private void PrintRedundantReferences(ProjectAnalysis analysis)
        {
            if (!analysis.RedundantReferences.Any())
            {
                Console.WriteLine("=== No Redundant References Found ===");
                Console.WriteLine("All package references are at their optimal level.");
                Console.WriteLine();
                return;
            }

            Console.WriteLine("=== Redundant References ===");
            foreach (var redundant in analysis.RedundantReferences.OrderBy(r => r.Project.Depth).ThenBy(r => r.Project.Name))
            {
                Console.WriteLine($"Project: {redundant.Project.Name}");
                Console.WriteLine($"  Redundant Package: {redundant.Package}");
                Console.WriteLine($"  Available From: {redundant.AvailableFrom.Name} (Depth: {redundant.AvailableFrom.Depth})");
                Console.WriteLine($"  Reason: {redundant.Reason}");
                Console.WriteLine();
            }
        }

        private void PrintCleanupRecommendations(ProjectAnalysis analysis)
        {
            if (!analysis.RedundantReferences.Any())
                return;

            Console.WriteLine("=== Cleanup Recommendations ===");

            var projectGroups = analysis.RedundantReferences
                .GroupBy(r => r.Project.Name)
                .OrderBy(g => g.First().Project.Depth);

            foreach (var projectGroup in projectGroups)
            {
                var project = projectGroup.First().Project;
                Console.WriteLine($"In project '{project.Name}':");
                Console.WriteLine($"  File: {project.FilePath}");
                Console.WriteLine("  Remove these PackageReference entries:");

                foreach (var redundant in projectGroup.OrderBy(r => r.Package.Name))
                {
                    Console.WriteLine($"    - <PackageReference Include=\"{redundant.Package.Name}\" Version=\"{redundant.Package.Version}\" />");
                    Console.WriteLine($"      (Available from: {redundant.AvailableFrom.Name})");
                }
                Console.WriteLine();
            }

            Console.WriteLine("Note: After making these changes, verify that your solution still builds correctly.");
            Console.WriteLine("Package references will be transitively available through project references.");
        }
    }
}