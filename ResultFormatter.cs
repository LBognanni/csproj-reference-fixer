using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace ReferenceFixer
{
    public class ResultFormatter
    {
        public void PrintAnalysis(ProjectAnalysis analysis, bool verbose = true)
        {
            if (verbose)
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
            else
            {
                // Minimal mode - show only redundant references and actions needed
                PrintMinimalRedundantReferences(analysis);
                PrintMinimalCleanupRecommendations(analysis);
            }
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

        public void PrintAnalysisWithFixes(ProjectAnalysis analysis, List<FixResult> fixResults, bool verbose = true)
        {
            if (verbose)
            {
                Console.WriteLine("=== Project Reference Analysis with Fixes ===");
                Console.WriteLine($"Root Project: {analysis.RootProject.Name}");
                Console.WriteLine($"Total Projects: {analysis.AllProjects.Count}");
                Console.WriteLine();

                // Show project hierarchy
                PrintProjectHierarchy(analysis);

                // Show what was fixed
                PrintFixResults(fixResults);
            }
            else
            {
                // Minimal mode - show only what was fixed
                PrintMinimalFixResults(fixResults);
            }

            // Show any remaining issues
            var failedFixes = fixResults.Where(r => !r.Success).ToList();
            if (failedFixes.Any())
            {
                PrintFixErrors(failedFixes);
            }

            Console.WriteLine();
            Console.WriteLine("=== Summary ===");
            var successfulFixes = fixResults.Where(r => r.Success).ToList();
            var totalRemovedPackages = successfulFixes.Sum(r => r.RemovedPackages.Count);
            var totalBumpedPackages = successfulFixes.Sum(r => r.BumpedPackages.Count);

            Console.WriteLine($"Projects fixed: {successfulFixes.Count}/{fixResults.Count}");
            Console.WriteLine($"Total package references removed: {totalRemovedPackages}");
            if (totalBumpedPackages > 0)
            {
                Console.WriteLine($"Total package versions bumped: {totalBumpedPackages}");
            }

            if (successfulFixes.Any())
            {
                var fixesWithBackups = successfulFixes.Where(r => !string.IsNullOrEmpty(r.BackupPath)).ToList();

                if (fixesWithBackups.Any())
                {
                    Console.WriteLine();
                    Console.WriteLine("Backup files created:");
                    foreach (var result in fixesWithBackups)
                    {
                        Console.WriteLine($"  {result.ProjectName}: {result.BackupPath}");
                    }
                    Console.WriteLine();
                    Console.WriteLine("Note: Backup files can be deleted once you've verified the changes work correctly.");
                }
                else
                {
                    Console.WriteLine();
                    Console.WriteLine("No backup files were created (--no-backup was used).");
                }

                Console.WriteLine("Recommendation: Build and test your solution to ensure everything still works.");
            }
        }

        private void PrintFixResults(List<FixResult> fixResults)
        {
            Console.WriteLine("=== Fix Results ===");

            var successfulFixes = fixResults.Where(r => r.Success).ToList();

            var hasChanges = successfulFixes.Any(r => r.RemovedPackages.Any() || r.BumpedPackages.Any());

            if (!hasChanges)
            {
                Console.WriteLine("No packages were successfully modified.");
                return;
            }

            foreach (var result in successfulFixes.OrderBy(r => r.ProjectName))
            {
                Console.WriteLine($"Project: {result.ProjectName}");
                Console.WriteLine($"  File: {result.ProjectPath}");
                if (!string.IsNullOrEmpty(result.BackupPath))
                {
                    Console.WriteLine($"  Backup: {result.BackupPath}");
                }
                else
                {
                    Console.WriteLine($"  Backup: No backup created (--no-backup)");
                }
                if (result.RemovedPackages.Any())
                {
                    Console.WriteLine($"  Removed packages:");
                    foreach (var package in result.RemovedPackages.OrderBy(p => p.Name))
                    {
                        Console.WriteLine($"    - {package.Name} (v{package.Version})");
                    }
                }

                if (result.BumpedPackages.Any())
                {
                    Console.WriteLine($"  Version bumps:");
                    foreach (var bump in result.BumpedPackages.OrderBy(b => b.OldPackage.Name))
                    {
                        Console.WriteLine($"    - {bump.OldPackage.Name}: v{bump.OldPackage.Version} → v{bump.NewPackage.Version}");
                    }
                }
                Console.WriteLine();
            }
        }

        private void PrintFixErrors(List<FixResult> failedFixes)
        {
            Console.WriteLine("=== Fix Errors ===");
            foreach (var result in failedFixes.OrderBy(r => r.ProjectName))
            {
                Console.WriteLine($"Project: {result.ProjectName}");
                Console.WriteLine($"  Error: {result.ErrorMessage}");
                Console.WriteLine();
            }
        }

        // Minimal output methods for non-verbose mode

        private void PrintMinimalRedundantReferences(ProjectAnalysis analysis)
        {
            if (!analysis.RedundantReferences.Any())
            {
                Console.WriteLine("No redundant references found.");
                return;
            }

            // Build version map to detect potential auto-bumps
            Dictionary<string, string> highestVersions = new();
            foreach (var kvp in analysis.PackageToProjects)
            {
                var versions = kvp.Value.SelectMany(p => p.PackageReferences)
                    .Where(pr => pr.Name.Equals(kvp.Key, StringComparison.OrdinalIgnoreCase))
                    .Select(pr => pr.Version)
                    .ToList();

                highestVersions[kvp.Key] = VersionHelper.GetHighestVersion(versions);
            }

            Console.WriteLine("Redundant package references found:");
            foreach (var redundant in analysis.RedundantReferences.OrderBy(r => r.Project.Name).ThenBy(r => r.Package.Name))
            {
                var packageName = redundant.Package.Name;
                var currentVersion = redundant.Package.Version;
                var availableFrom = redundant.AvailableFrom.Name;

                // Check if auto-bump would update this package
                string versionInfo = $"v{currentVersion}";
                if (highestVersions.ContainsKey(packageName) &&
                    VersionHelper.IsHigherVersion(highestVersions[packageName], currentVersion))
                {
                    versionInfo = $"v{currentVersion} → v{highestVersions[packageName]}";
                }

                Console.WriteLine($"  {redundant.Project.Name}: {packageName} {versionInfo} (available from {availableFrom})");
            }
        }

        private void PrintMinimalCleanupRecommendations(ProjectAnalysis analysis)
        {
            if (!analysis.RedundantReferences.Any())
                return;

            Console.WriteLine();
            Console.WriteLine("Run with --fix to remove these redundant references:");
            Console.WriteLine($"  dotnet run -- \"{analysis.RootProject.FilePath}\" --fix");
        }

        private void PrintMinimalFixResults(List<FixResult> fixResults)
        {
            var successfulFixes = fixResults.Where(r => r.Success).ToList();
            var hasChanges = successfulFixes.Any(r => r.RemovedPackages.Any() || r.BumpedPackages.Any());

            if (!hasChanges)
            {
                Console.WriteLine("No changes made.");
                return;
            }

            Console.WriteLine("Changes made:");

            foreach (var result in successfulFixes.OrderBy(r => r.ProjectName))
            {
                if (result.RemovedPackages.Any() || result.BumpedPackages.Any())
                {
                    Console.WriteLine($"  {result.ProjectName}:");

                    foreach (var package in result.RemovedPackages.OrderBy(p => p.Name))
                    {
                        Console.WriteLine($"    - Removed: {package.Name} v{package.Version}");
                    }

                    foreach (var bump in result.BumpedPackages.OrderBy(b => b.OldPackage.Name))
                    {
                        Console.WriteLine($"    - Updated: {bump.OldPackage.Name} v{bump.OldPackage.Version} → v{bump.NewPackage.Version}");
                    }
                }
            }

            var totalRemovedPackages = successfulFixes.Sum(r => r.RemovedPackages.Count);
            var totalBumpedPackages = successfulFixes.Sum(r => r.BumpedPackages.Count);

            Console.WriteLine();
            Console.WriteLine($"Summary: {totalRemovedPackages} removed, {totalBumpedPackages} updated across {successfulFixes.Count} projects");
        }

        // JSON output methods

        public void PrintAnalysisAsJson(ProjectAnalysis analysis)
        {
            // Build version map to detect potential auto-bumps
            Dictionary<string, string> highestVersions = new();
            foreach (var kvp in analysis.PackageToProjects)
            {
                var versions = kvp.Value.SelectMany(p => p.PackageReferences)
                    .Where(pr => pr.Name.Equals(kvp.Key, StringComparison.OrdinalIgnoreCase))
                    .Select(pr => pr.Version)
                    .ToList();

                highestVersions[kvp.Key] = VersionHelper.GetHighestVersion(versions);
            }

            var jsonOutput = new
            {
                rootProject = new
                {
                    name = analysis.RootProject.Name,
                    filePath = analysis.RootProject.FilePath
                },
                totalProjects = analysis.AllProjects.Count,
                projects = analysis.AllProjects.OrderBy(p => p.Depth).ThenBy(p => p.Name).Select(p => new
                {
                    name = p.Name,
                    filePath = p.FilePath,
                    depth = p.Depth,
                    packages = p.PackageReferences.Select(pr => new
                    {
                        name = pr.Name,
                        version = pr.Version
                    }).ToArray(),
                    projectReferences = p.ProjectReferences.ToArray()
                }).ToArray(),
                redundantReferences = analysis.RedundantReferences.OrderBy(r => r.Project.Name).ThenBy(r => r.Package.Name).Select(r => new
                {
                    project = new
                    {
                        name = r.Project.Name,
                        filePath = r.Project.FilePath
                    },
                    package = new
                    {
                        name = r.Package.Name,
                        currentVersion = r.Package.Version,
                        availableVersion = highestVersions.ContainsKey(r.Package.Name) &&
                                         VersionHelper.IsHigherVersion(highestVersions[r.Package.Name], r.Package.Version)
                                         ? highestVersions[r.Package.Name] : null
                    },
                    availableFrom = new
                    {
                        name = r.AvailableFrom.Name,
                        filePath = r.AvailableFrom.FilePath,
                        depth = r.AvailableFrom.Depth
                    },
                    reason = r.Reason
                }).ToArray(),
                packageDistribution = analysis.PackageToProjects.OrderBy(x => x.Key).Select(kvp => new
                {
                    packageName = kvp.Key,
                    projects = kvp.Value.OrderBy(p => p.Depth).Select(p => new
                    {
                        name = p.Name,
                        version = p.PackageReferences.First(pr => pr.Name.Equals(kvp.Key, StringComparison.OrdinalIgnoreCase)).Version,
                        depth = p.Depth
                    }).ToArray()
                }).ToArray()
            };

            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };

            string json = JsonSerializer.Serialize(jsonOutput, options);
            Console.WriteLine(json);
        }

        public void PrintAnalysisWithFixesAsJson(ProjectAnalysis analysis, List<FixResult> fixResults)
        {
            var jsonOutput = new
            {
                rootProject = new
                {
                    name = analysis.RootProject.Name,
                    filePath = analysis.RootProject.FilePath
                },
                totalProjects = analysis.AllProjects.Count,
                projects = analysis.AllProjects.OrderBy(p => p.Depth).ThenBy(p => p.Name).Select(p => new
                {
                    name = p.Name,
                    filePath = p.FilePath,
                    depth = p.Depth,
                    packages = p.PackageReferences.Select(pr => new
                    {
                        name = pr.Name,
                        version = pr.Version
                    }).ToArray()
                }).ToArray(),
                fixResults = fixResults.OrderBy(r => r.ProjectName).Select(r => new
                {
                    projectName = r.ProjectName,
                    projectPath = r.ProjectPath,
                    success = r.Success,
                    errorMessage = r.ErrorMessage,
                    backupPath = r.BackupPath,
                    removedPackages = r.RemovedPackages.OrderBy(p => p.Name).Select(p => new
                    {
                        name = p.Name,
                        version = p.Version
                    }).ToArray(),
                    bumpedPackages = r.BumpedPackages.OrderBy(b => b.OldPackage.Name).Select(b => new
                    {
                        name = b.OldPackage.Name,
                        oldVersion = b.OldPackage.Version,
                        newVersion = b.NewPackage.Version
                    }).ToArray()
                }).ToArray(),
                summary = new
                {
                    totalProjectsFixed = fixResults.Count(r => r.Success),
                    totalProjectsAttempted = fixResults.Count,
                    totalPackagesRemoved = fixResults.Where(r => r.Success).Sum(r => r.RemovedPackages.Count),
                    totalPackagesBumped = fixResults.Where(r => r.Success).Sum(r => r.BumpedPackages.Count),
                    hasErrors = fixResults.Any(r => !r.Success)
                }
            };

            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };

            string json = JsonSerializer.Serialize(jsonOutput, options);
            Console.WriteLine(json);
        }
    }
}