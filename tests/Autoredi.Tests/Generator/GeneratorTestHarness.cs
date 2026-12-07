using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Autoredi.Tests.Generator;

/// <summary>
/// Runs the Autoredi generator against hermetic in-memory sources and returns the
/// generated trees plus generator and compilation diagnostics. The compilation references
/// the real shipped Autoredi attribute assembly, so these tests cannot drift from the
/// public attribute surface.
/// </summary>
internal static class GeneratorTestHarness
{
    private static readonly Lazy<ImmutableArray<MetadataReference>> References = new(BuildReferences);

    public static (ImmutableArray<Diagnostic> Diagnostics, ImmutableDictionary<string, string> Sources) Run(
        string userSource,
        string assemblyName = "Probe",
        bool executable = false,
        bool diagnoseDocumentation = false,
        IEnumerable<MetadataReference>? extraReferences = null)
    {
        var parseOptions = new CSharpParseOptions(
            documentationMode: diagnoseDocumentation ? DocumentationMode.Diagnose : DocumentationMode.None);
        var syntaxTrees = new List<SyntaxTree>
        {
            CSharpSyntaxTree.ParseText(userSource, parseOptions, path: "UserSource.cs"),
        };

        if (executable)
        {
            syntaxTrees.Add(CSharpSyntaxTree.ParseText(
                "internal static class EntryPoint { private static void Main() { } }",
                parseOptions,
                path: "EntryPoint.cs"));
        }

        var references = extraReferences is null
            ? References.Value
            : References.Value.AddRange(extraReferences);
        var compilation = CSharpCompilation.Create(
            assemblyName,
            syntaxTrees,
            references,
            new CSharpCompilationOptions(executable ? OutputKind.ConsoleApplication : OutputKind.DynamicallyLinkedLibrary));

        var driver = CSharpGeneratorDriver.Create(new global::Autoredi.Generators.AutorediGenerator());
        var result = driver.RunGenerators(compilation).GetRunResult();

        var sources = result.GeneratedTrees.ToImmutableDictionary(
            tree => Path.GetFileName(tree.FilePath),
            tree => tree.GetText().ToString(),
            StringComparer.Ordinal);

        var outputCompilation = compilation.AddSyntaxTrees(result.GeneratedTrees);
        var diagnostics = result.Diagnostics.AddRange(outputCompilation.GetDiagnostics());

        return (diagnostics, sources);
    }

    private static ImmutableArray<MetadataReference> BuildReferences()
    {
        var runtimeDir = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        var paths = new SortedSet<string>(StringComparer.Ordinal)
        {
            typeof(object).Assembly.Location,
            Path.Combine(runtimeDir, "System.Runtime.dll"),
            Path.Combine(runtimeDir, "System.Runtime.Extensions.dll"),
            Path.Combine(runtimeDir, "System.Collections.dll"),
            Path.Combine(runtimeDir, "System.ComponentModel.dll"),
            Path.Combine(runtimeDir, "System.Linq.dll"),
            typeof(IServiceCollection).Assembly.Location,
            typeof(ServiceCollection).Assembly.Location,
            typeof(global::Autoredi.Attributes.AutorediAttribute).Assembly.Location,
        };

        return paths
            .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
            .ToImmutableArray();
    }

    /// <summary>
    /// Compiles a source into an in-memory library reference, so aggregation tests can
    /// present a real referenced assembly to the marker probe.
    /// </summary>
    public static MetadataReference CompileLibrary(string assemblyName, string source)
    {
        var compilation = CSharpCompilation.Create(
            assemblyName,
            [CSharpSyntaxTree.ParseText(source, path: assemblyName + ".cs")],
            References.Value,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        return compilation.ToMetadataReference();
    }

    public static bool HasDiagnostic(ImmutableArray<Diagnostic> diagnostics, string id) =>
        diagnostics.Any(diagnostic => diagnostic.Id == id);

    public static bool HasLocatedDiagnostic(ImmutableArray<Diagnostic> diagnostics, string id) =>
        diagnostics.Any(diagnostic => diagnostic.Id == id && diagnostic.Location != Location.None);

    public static bool HasCompilationErrors(ImmutableArray<Diagnostic> diagnostics) =>
        diagnostics.Any(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error
            && diagnostic.Id.StartsWith("CS", StringComparison.Ordinal));

    public static bool SourceContains(ImmutableDictionary<string, string> sources, string fragment) =>
        sources.Values.Any(source => source.Contains(fragment, StringComparison.Ordinal));
}
