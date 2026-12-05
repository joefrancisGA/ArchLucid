using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

string[] paths = Console.In.ReadToEnd().Split('\0', StringSplitOptions.RemoveEmptyEntries);
var options = new CSharpParseOptions(LanguageVersion.Preview);
int errors = 0;

foreach (string path in paths)
{
    SyntaxTree tree = CSharpSyntaxTree.ParseText(File.ReadAllText(path), options, path);
    foreach (Diagnostic diagnostic in tree.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error))
    {
        Console.Error.WriteLine(diagnostic);
        errors++;
    }
}

Console.Out.WriteLine($"C# syntax: {paths.Length} changed file(s), {errors} error(s).");
return errors == 0 ? 0 : 1;
