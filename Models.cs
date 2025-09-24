using System;
using System.Collections.Generic;
using System.Linq;

namespace ReferenceFixer
{
    public class PackageReference
    {
        public string Name { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        public bool HasPrivateAssets { get; set; } = false;

        public override string ToString() => $"{Name} ({Version})";

        public override bool Equals(object? obj)
        {
            if (obj is PackageReference other)
                return Name.Equals(other.Name, StringComparison.OrdinalIgnoreCase);
            return false;
        }

        public override int GetHashCode()
        {
            return Name.ToLowerInvariant().GetHashCode();
        }
    }

    public class ProjectInfo
    {
        public string FilePath { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public List<PackageReference> PackageReferences { get; set; } = new();
        public List<string> ProjectReferences { get; set; } = new();
        public int Depth { get; set; }
    }

    public class ProjectAnalysis
    {
        public ProjectInfo RootProject { get; set; } = new();
        public List<ProjectInfo> AllProjects { get; set; } = new();
        public Dictionary<string, List<ProjectInfo>> PackageToProjects { get; set; } = new();
        public List<RedundantReference> RedundantReferences { get; set; } = new();
    }

    public class RedundantReference
    {
        public ProjectInfo Project { get; set; } = new();
        public PackageReference Package { get; set; } = new();
        public ProjectInfo AvailableFrom { get; set; } = new();
        public string Reason { get; set; } = string.Empty;
    }

    public class VersionBump
    {
        public ProjectInfo Project { get; set; } = new();
        public PackageReference OldPackage { get; set; } = new();
        public PackageReference NewPackage { get; set; } = new();
        public string Reason { get; set; } = string.Empty;
    }

    public static class VersionHelper
    {
        public static bool IsHigherVersion(string version1, string version2)
        {
            if (string.IsNullOrEmpty(version1) || string.IsNullOrEmpty(version2))
                return false;

            try
            {
                var v1 = new Version(NormalizeVersion(version1));
                var v2 = new Version(NormalizeVersion(version2));
                return v1 > v2;
            }
            catch
            {
                // If version parsing fails, fall back to string comparison
                return string.Compare(version1, version2, StringComparison.OrdinalIgnoreCase) > 0;
            }
        }

        public static string GetHighestVersion(IEnumerable<string> versions)
        {
            if (!versions.Any())
                return string.Empty;

            return versions
                .Where(v => !string.IsNullOrEmpty(v))
                .OrderByDescending(v => v, new VersionComparer())
                .First();
        }

        public static string NormalizeVersion(string version)
        {
            // Remove any non-numeric suffixes like "-beta", "-alpha", etc.
            var parts = version.Split('-')[0];

            // Ensure we have at least Major.Minor.Build.Revision format
            var segments = parts.Split('.');
            while (segments.Length < 4)
            {
                segments = segments.Concat(new[] { "0" }).ToArray();
            }

            return string.Join(".", segments.Take(4));
        }
    }

    public class VersionComparer : IComparer<string>
    {
        public int Compare(string? x, string? y)
        {
            if (string.IsNullOrEmpty(x) && string.IsNullOrEmpty(y)) return 0;
            if (string.IsNullOrEmpty(x)) return -1;
            if (string.IsNullOrEmpty(y)) return 1;

            try
            {
                var v1 = new Version(VersionHelper.NormalizeVersion(x));
                var v2 = new Version(VersionHelper.NormalizeVersion(y));
                return v1.CompareTo(v2);
            }
            catch
            {
                return string.Compare(x, y, StringComparison.OrdinalIgnoreCase);
            }
        }
    }
}