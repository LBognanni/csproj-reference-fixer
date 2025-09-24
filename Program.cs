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
                Console.WriteLine("Usage: ReferenceFixer <path-to-csproj-file> [--fix]");
                Console.WriteLine("Analyzes project references and identifies redundant package references.");
                Console.WriteLine("  --fix    Automatically remove redundant package references");
                return;
            }

            string csprojPath = args[0];
            bool fixMode = args.Contains("--fix");

            if (!File.Exists(csprojPath))
            {
                Console.WriteLine($"Error: File '{csprojPath}' not found.");
                return;
            }

            try
            {
                var analyzer = new ProjectAnalyzer();
                var analysis = analyzer.AnalyzeProject(csprojPath);

                if (fixMode && analysis.RedundantReferences.Any())
                {
                    var fixer = new ProjectFixer();
                    var fixResults = fixer.FixRedundantReferences(analysis);

                    var formatter = new ResultFormatter();
                    formatter.PrintAnalysisWithFixes(analysis, fixResults);
                }
                else
                {
                    var formatter = new ResultFormatter();
                    formatter.PrintAnalysis(analysis);

                    if (analysis.RedundantReferences.Any())
                    {
                        Console.WriteLine();
                        Console.WriteLine("To automatically fix these issues, run with --fix parameter:");
                        Console.WriteLine($"  dotnet run -- \"{csprojPath}\" --fix");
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