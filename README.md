# Reference Fixer

A C# command line application that analyzes project dependency trees and identifies redundant package references in .csproj files.

## Overview

When working with multiple C# projects that reference each other, it's common to end up with redundant package references. For example, if Project A references Package X, and Project B references both Project A and Package X, then Project B's reference to Package X is redundant since it's already available transitively through Project A.

This tool analyzes your project dependency graph and recommends which package references can be safely removed to keep packages only at the lowest level in the dependency chain.

## Quick Start

```bash
# Clone and build
git clone <repository-url>
cd reference-fixer
dotnet build

# Analyze your project
dotnet run -- YourProject/YourProject.csproj

# Fix issues automatically
dotnet run -- YourProject/YourProject.csproj --fix
```

## Usage

### Analysis Mode (Default)
```bash
dotnet run -- <path-to-csproj-file>
```
Shows what redundant references exist without making changes.

### Fix Mode
```bash
dotnet run -- <path-to-csproj-file> --fix
```
Automatically removes redundant package references with backup creation.

### Additional Options

**Skip backups** (faster, but no safety net):
```bash
dotnet run -- <path-to-csproj-file> --fix --no-backup
```

**Version consolidation** (bump packages to highest version found):
```bash
dotnet run -- <path-to-csproj-file> --fix --auto-bump
```

**Verbose output** (show detailed project hierarchy and package distribution):
```bash
dotnet run -- <path-to-csproj-file> --verbose
```

**All options combined**:
```bash
dotnet run -- <path-to-csproj-file> --fix --no-backup --auto-bump --verbose
```

## Features

### Core Functionality
- **Dependency Analysis**: Traverses project references to build complete dependency tree
- **Redundancy Detection**: Identifies packages available transitively through project references
- **Version Consolidation**: Updates packages to highest version found across all projects
- **Safe Cleanup**: Removes only truly redundant references
- **Flexible Output**: Minimal output by default, detailed output with --verbose flag

### Safety Features
- **Automatic Backups**: Creates timestamped backup files before making changes
- **Parameter Validation**: Warns about invalid parameter combinations
- **Atomic Operations**: If errors occur, original files are restored from backup
- **Detailed Reporting**: Shows exactly what was changed and why

## Sample Output

### Analysis Mode (Default - Minimal)
```
Redundant package references found:
  MyProject: Newtonsoft.Json v13.0.3 (available from BaseProject)

Run with --fix to remove these redundant references:
  dotnet run -- "MyProject.csproj" --fix
```

### Analysis Mode (Verbose)
```
=== Project Reference Analysis ===
Root Project: MyProject
Total Projects: 3

=== Project Hierarchy ===
Depth 0:
  - MyProject (2 packages)
Depth 1:
  - BaseProject (1 packages)

=== Package Distribution ===
Package: Newtonsoft.Json
  - BaseProject (v13.0.3) [Depth: 1]
  - MyProject (v13.0.3) [Depth: 0]

=== Redundant References ===
Project: MyProject
  Redundant Package: Newtonsoft.Json (13.0.3)
  Available From: BaseProject (Depth: 1)
  Reason: Package is available transitively through project reference

=== Cleanup Recommendations ===
In project 'MyProject':
  File: C:\Path\To\MyProject.csproj
  Remove these PackageReference entries:
    - <PackageReference Include="Newtonsoft.Json" Version="13.0.3" />
      (Available from: BaseProject)

To automatically fix these issues, run with --fix parameter:
  dotnet run -- "MyProject.csproj" --fix
```

### Fix Mode Results (Default - Minimal)
```
Changes made:
  MyProject:
    - Removed: Newtonsoft.Json v13.0.3
    - Updated: Serilog v1.12.0 → v2.10.0

Summary: 1 removed, 1 updated across 1 projects
```

### Fix Mode Results (Verbose)
```
=== Project Reference Analysis with Fixes ===
Root Project: MyProject
Total Projects: 3

=== Project Hierarchy ===
Depth 0:
  - MyProject (1 packages)
Depth 1:
  - BaseProject (1 packages)

=== Fix Results ===
Project: MyProject
  File: C:\Path\To\MyProject.csproj
  Backup: C:\Path\To\MyProject.backup_20240924_110823.csproj
  Removed packages:
    - Newtonsoft.Json (v13.0.3)
  Version bumps:
    - Serilog: v1.12.0 → v2.10.0

=== Summary ===
Projects fixed: 1/1
Total package references removed: 1
Total package versions bumped: 1

Backup files created:
  MyProject: C:\Path\To\MyProject.backup_20240924_110823.csproj

Recommendation: Build and test your solution to ensure everything still works.
```

## Auto-Bump Feature

The `--auto-bump` parameter enables version consolidation:

- **Identifies Version Inconsistencies**: Finds packages with different versions across projects
- **Consolidates to Highest Version**: Updates all instances to the highest version found
- **Works with Cleanup**: Combines with redundant reference removal for complete optimization

This is especially useful for:
- Large solutions with many projects
- Ensuring consistent package versions across your codebase
- Reducing potential version conflicts

## Troubleshooting

### Common Issues

**File not found errors**: Ensure you provide the full path to your .csproj file.

**Permission errors**: Make sure you have write access to the project directories.

**Build failures after cleanup**: This is rare, but if it happens:
1. Use the created backup files to restore your projects
2. Check the analysis output to understand what was removed
3. Some packages might be used via reflection or other indirect methods

### Getting Help

For detailed technical information, see [ARCHITECTURE.md](./ARCHITECTURE.md).

For issues and feature requests, please use the project's issue tracker.

## Contributing

See [ARCHITECTURE.md](./ARCHITECTURE.md) for technical details about the codebase structure and implementation.