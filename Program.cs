using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace ReferenceFixer
{
    class Program
    {
        static void Main(string[] args)
        {
            if (args.Length == 0)
            {
                Console.WriteLine("Usage: ReferenceFixer <path-to-csproj-file> [--fix] [--no-backup] [--auto-bump] [--verbose] [--json]");
                Console.WriteLine("Analyzes project references and identifies redundant package references.");
                Console.WriteLine("  --fix        Automatically remove redundant package references");
                Console.WriteLine("  --no-backup  Skip creating backup files (use with --fix)");
                Console.WriteLine("  --auto-bump  Update packages to highest version found across all projects (use with --fix)");
                Console.WriteLine("  --verbose    Show detailed project hierarchy and package distribution");
                Console.WriteLine("  --json       Output results in JSON format (ignores --verbose)");
                return;
            }

            string csprojPath = args[0];
            bool fixMode = args.Contains("--fix");
            bool noBackup = args.Contains("--no-backup");
            bool autoBump = args.Contains("--auto-bump");
            bool verbose = args.Contains("--verbose");
            bool jsonOutput = args.Contains("--json");

            if (!File.Exists(csprojPath))
            {
                Console.WriteLine($"Error: File '{csprojPath}' not found.");
                return;
            }

            try
            {
                // Validate parameters
                if (autoBump && !fixMode && !jsonOutput)
                {
                    Console.WriteLine("Warning: --auto-bump can only be used with --fix parameter.");
                    Console.WriteLine("Proceeding with analysis only.");
                    Console.WriteLine();
                }

                var analyzer = new ProjectAnalyzer();
                var analysis = analyzer.AnalyzeProject(csprojPath);

                if (fixMode)
                {
                    var fixer = new ProjectFixer();
                    var fixResults = fixer.FixRedundantReferences(analysis, !noBackup, autoBump);

                    var formatter = new ResultFormatter();
                    if (jsonOutput)
                    {
                        formatter.PrintAnalysisWithFixesAsJson(analysis, fixResults);
                    }
                    else
                    {
                        formatter.PrintAnalysisWithFixes(analysis, fixResults, verbose);
                    }
                }
                else if (noBackup && !fixMode)
                {
                    if (!jsonOutput)
                    {
                        Console.WriteLine("Warning: --no-backup can only be used with --fix parameter.");
                        Console.WriteLine("Proceeding with analysis only.");
                        Console.WriteLine();
                    }

                    var formatter = new ResultFormatter();
                    if (jsonOutput)
                    {
                        formatter.PrintAnalysisAsJson(analysis);
                    }
                    else
                    {
                        formatter.PrintAnalysis(analysis, verbose);
                    }

                    if (analysis.RedundantReferences.Any() && !jsonOutput)
                    {
                        Console.WriteLine();
                        Console.WriteLine("To automatically fix these issues, run with --fix parameter:");
                        Console.WriteLine($"  dotnet run -- \"{csprojPath}\" --fix");
                    }
                }
                else
                {
                    var formatter = new ResultFormatter();
                    if (jsonOutput)
                    {
                        formatter.PrintAnalysisAsJson(analysis);
                    }
                    else
                    {
                        formatter.PrintAnalysis(analysis, verbose);
                    }

                    if (analysis.RedundantReferences.Any() && !jsonOutput)
                    {
                        Console.WriteLine();
                        Console.WriteLine("To automatically fix these issues, run with --fix parameter:");
                        Console.WriteLine($"  dotnet run -- \"{csprojPath}\" --fix");
                        Console.WriteLine("To also update packages to highest versions, add --auto-bump:");
                        Console.WriteLine($"  dotnet run -- \"{csprojPath}\" --fix --auto-bump");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error analyzing project: {ex.Message}");
            }
        }
    }
}