using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Linq;

namespace ReferenceFixer
{
    class Program
    {
        static void Main(string[] args)
        {
            if (args.Length == 0)
            {
                Console.WriteLine("Usage: ReferenceFixer <path-to-csproj-file>");
                Console.WriteLine("Analyzes project references and identifies redundant package references.");
                return;
            }

            string csprojPath = args[0];

            if (!File.Exists(csprojPath))
            {
                Console.WriteLine($"Error: File '{csprojPath}' not found.");
                return;
            }

            try
            {
                var analyzer = new ProjectAnalyzer();
                var analysis = analyzer.AnalyzeProject(csprojPath);

                var formatter = new ResultFormatter();
                formatter.PrintAnalysis(analysis);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error analyzing project: {ex.Message}");
            }
        }
    }
}