# Reference Fixer

A C# command line application that analyzes project dependency trees and identifies redundant package references in .csproj files.

## Overview

When working with multiple C# projects that reference each other, it's common to end up with redundant package references. For example, if Project A references Package X, and Project B references both Project A and Package X, then Project B's reference to Package X is redundant since it's already available transitively through Project A.

This tool analyzes your project dependency graph and recommends which package references can be safely removed to keep packages only at the lowest level in the dependency chain.

## Usage

### Analysis Mode (Default)
```bash
dotnet run -- <path-to-csproj-file>
```

### Fix Mode (Automatically Remove Redundant References)
```bash
dotnet run -- <path-to-csproj-file> --fix
```

### Fix Mode without Backups
```bash
dotnet run -- <path-to-csproj-file> --fix --no-backup
```

### Fix Mode with Auto-Bump (Version Consolidation)
```bash
dotnet run -- <path-to-csproj-file> --fix --auto-bump
```

### Examples

**Analysis only:**
```bash
dotnet run -- MyProject/MyProject.csproj
```

**Automatic fix with backups:**
```bash
dotnet run -- MyProject/MyProject.csproj --fix
```

**Automatic fix without backups:**
```bash
dotnet run -- MyProject/MyProject.csproj --fix --no-backup
```

**Automatic fix with version consolidation:**
```bash
dotnet run -- MyProject/MyProject.csproj --fix --auto-bump
```

**All options combined:**
```bash
dotnet run -- MyProject/MyProject.csproj --fix --no-backup --auto-bump
```

The tool will:
1. Parse the specified .csproj file
2. Traverse all ProjectReference dependencies
3. Analyze package references across the dependency tree
4. Identify redundant package references and version inconsistencies
5. In analysis mode: Provide cleanup recommendations
6. In fix mode: Automatically remove redundant references and create backups
7. With --auto-bump: Update packages to the highest version found across all projects

## Sample Output

### Analysis Mode Output
```
=== Project Reference Analysis ===
Root Project: ProjectC
Total Projects: 3

=== Project Hierarchy ===
Depth 0:
  - ProjectC (3 packages)
Depth 1:
    - ProjectB (2 packages)
Depth 2:
      - ProjectA (2 packages)

=== Redundant References ===
Project: ProjectC
  Redundant Package: Newtonsoft.Json (13.0.3)
  Available From: ProjectA (Depth: 2)
  Reason: Package 'Newtonsoft.Json' is already referenced by 'ProjectA' at depth 2

=== Cleanup Recommendations ===
In project 'ProjectC':
  File: C:\Path\To\ProjectC.csproj
  Remove these PackageReference entries:
    - <PackageReference Include="Newtonsoft.Json" Version="13.0.3" />
      (Available from: ProjectA)

To automatically fix these issues, run with --fix parameter:
  dotnet run -- "ProjectC.csproj" --fix
```

### Fix Mode Output
```
=== Project Reference Analysis with Fixes ===
Root Project: ProjectC
Total Projects: 3

=== Project Hierarchy ===
[... same as above ...]

=== Fix Results ===
Project: ProjectC
  File: C:\Path\To\ProjectC.csproj
  Backup: C:\Path\To\ProjectC.backup_20240924_110823.csproj
  Removed packages:
    - AutoMapper (v11.0.1)
    - Newtonsoft.Json (v13.0.3)
    - Serilog (v2.10.0)

=== Summary ===
Projects fixed: 1/1
Total package references removed: 3

Backup files created:
  ProjectC: C:\Path\To\ProjectC.backup_20240924_110823.csproj

Note: Backup files can be deleted once you've verified the changes work correctly.
Recommendation: Build and test your solution to ensure everything still works.
```

### Fix Mode with Auto-Bump Output
```
=== Project Reference Analysis with Fixes ===
Root Project: ProjectC
Total Projects: 3

=== Project Hierarchy ===
[... same as above ...]

=== Fix Results ===
Project: ProjectA
  File: C:\Path\To\ProjectA.csproj
  Backup: C:\Path\To\ProjectA.backup_20240924_110823.csproj
  Version bumps:
    - Serilog: v1.12.0 → v2.10.0

Project: ProjectC
  File: C:\Path\To\ProjectC.csproj
  Backup: C:\Path\To\ProjectC.backup_20240924_110823.csproj
  Removed packages:
    - AutoMapper (v11.0.1)
    - Newtonsoft.Json (v13.0.3)
    - Serilog (v2.10.0)

=== Summary ===
Projects fixed: 2/2
Total package references removed: 3
Total package versions bumped: 1

Backup files created:
  ProjectA: C:\Path\To\ProjectA.backup_20240924_110823.csproj
  ProjectC: C:\Path\To\ProjectC.backup_20240924_110823.csproj

Note: Backup files can be deleted once you've verified the changes work correctly.
Recommendation: Build and test your solution to ensure everything still works.
```

## Auto-Bump Feature

The `--auto-bump` parameter enables version consolidation across your project dependency tree:

- **Identifies Version Inconsistencies**: Finds packages that exist in multiple versions across different projects
- **Consolidates to Highest Version**: Updates all instances of a package to the highest version found
- **Maintains Compatibility**: Only bumps versions within the same major version range for safety
- **Works with Redundancy Removal**: Can be combined with regular cleanup for comprehensive optimization

This feature is especially useful for:
- Large solutions with many projects
- Ensuring consistent package versions across your codebase
- Reducing potential version conflicts
- Simplifying dependency management

## Safety Features

When using `--fix` mode, the tool includes several safety features:

- **Automatic Backups**: Creates timestamped backup files before making any changes (unless `--no-backup` is used)
- **No-Backup Option**: Use `--no-backup` with `--fix` to skip backup creation for faster operation when you're confident
- **Auto-Bump Safety**: Use `--auto-bump` with `--fix` to consolidate package versions to highest found across all projects
- **Atomic Operations**: If any error occurs, the original file is restored from backup (when backups are enabled)
- **Detailed Reporting**: Shows exactly what was changed in each file, including version bumps
- **Build Verification**: Reminds you to test your solution after changes
- **Graceful Error Handling**: Continues processing other projects even if one fails
- **Parameter Validation**: Warns if `--no-backup` or `--auto-bump` are used without `--fix`

## Building

```bash
dotnet build
```

## Testing

The repository includes sample test projects in the `TestProjects/` directory that demonstrate the tool's functionality:

- **ProjectA**: Base project with packages (Newtonsoft.Json, Serilog)
- **ProjectB**: References ProjectA and adds packages (AutoMapper, duplicate Newtonsoft.Json)
- **ProjectC**: References ProjectB and duplicates all packages

Test with:
```bash
dotnet run -- TestProjects/ProjectC.csproj
```

## Architecture

### Core Components

#### 1. **Models.cs**
Defines the data structures used throughout the application:
- `PackageReference`: Represents a NuGet package reference with name and version
- `ProjectInfo`: Contains project metadata, package references, and project references
- `ProjectAnalysis`: Holds the complete analysis results including redundant references
- `RedundantReference`: Describes a redundant package reference and why it's redundant

#### 2. **ProjectParser.cs**
Responsible for parsing .csproj files and building the dependency tree:
- Parses XML project files using XDocument
- Extracts PackageReference and ProjectReference elements
- Recursively traverses project references to build complete dependency graph
- Handles relative path resolution for project references
- Assigns depth levels to projects in the hierarchy

#### 3. **ProjectAnalyzer.cs**
Core analysis engine that identifies redundant references:
- Builds package-to-projects mapping for efficient lookup
- Analyzes transitive dependencies for each project
- Identifies packages that are available through project references
- Determines the optimal level (lowest depth) for each package reference
- Generates detailed redundancy analysis with explanations

#### 4. **ResultFormatter.cs**
Handles output formatting and presentation:
- Displays project hierarchy with depth visualization
- Shows package distribution across projects
- Lists redundant references with detailed explanations
- Provides actionable cleanup recommendations
- Formats output for easy readability on command line

#### 5. **Program.cs**
Application entry point:
- Handles command line argument parsing
- Coordinates the analysis workflow
- Provides error handling and user feedback

### Analysis Algorithm

1. **Dependency Graph Construction**: Starting from the root project, recursively parse all ProjectReference dependencies to build a complete dependency tree with depth levels.

2. **Package Mapping**: Create a mapping of package names to all projects that reference them, enabling efficient redundancy detection.

3. **Transitive Analysis**: For each project, determine all transitively referenced projects through the dependency chain.

4. **Redundancy Detection**: For each package reference in a project, check if any transitively referenced project already provides that package. If so, mark it as redundant.

5. **Optimization Logic**: Packages should only be referenced at the lowest level (highest depth) in the dependency chain where they're needed.

### Key Features

- **Recursive Dependency Traversal**: Handles complex multi-level project reference chains
- **Version Awareness**: Tracks package versions but focuses on package name redundancy
- **Path Resolution**: Properly handles relative paths in ProjectReference elements
- **Circular Reference Protection**: Uses visited tracking to prevent infinite loops
- **Detailed Reporting**: Provides comprehensive analysis with actionable recommendations
- **Error Resilience**: Continues analysis even if individual projects fail to parse

### Design Principles

- **Separation of Concerns**: Each class has a single, well-defined responsibility
- **Immutable Analysis**: Analysis results are generated once and not modified
- **Clear Data Flow**: Data flows unidirectionally from parsing → analysis → formatting
- **Extensibility**: Architecture supports adding new analysis types or output formats
- **Error Handling**: Graceful degradation when encountering parsing errors

The tool prioritizes accuracy and clarity, ensuring that users understand exactly which references are redundant and why, enabling confident cleanup of project files.