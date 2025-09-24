using System;
using System.Collections.Generic;

namespace ReferenceFixer
{
    public class PackageReference
    {
        public string Name { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;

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
}