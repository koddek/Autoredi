using System.Text;
using BenchmarkDotNet.Attributes;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.Extensions.DependencyInjection;

namespace Autoredi.Benchmarks.Benchmarks;

/// <summary>
/// Cold-run cost of the Autoredi generator itself: building the in-memory compilation is
/// excluded; each measured call re-runs every pipeline from a fresh driver. 200 attributed
/// classes gives the benchmark enough work to separate pipeline selection from overhead.
/// The compilation references the real shipped attribute assembly, so the benchmark cannot
/// drift from the public attribute surface.
/// </summary>
[MemoryDiagnoser]
public class GeneratorBenchmarks
{
    private CSharpCompilation _compilation = null!;

    private static string UserSourceClasses => BuildUserSource();

    private static string BuildUserSource()
    {
        var builder = new StringBuilder(capacity: 200 * 128);
        builder.AppendLine("namespace Bench;");
        builder.AppendLine("public interface IMarker { }");
        for (var i = 0; i < 200; i++)
        {
            builder.Append("[global::Autoredi.Attributes.Autoredi(Microsoft.Extensions.DependencyInjection.ServiceLifetime.Scoped, typeof(IMarker))] public class Service");
            builder.Append(i);
            builder.AppendLine(" : IMarker { }");
        }

        return builder.ToString();
    }

    [GlobalSetup]
    public void Setup()
    {
        var runtimeDir = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        var references = new List<MetadataReference>
        {
            MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
            MetadataReference.CreateFromFile(Path.Combine(runtimeDir, "System.Runtime.dll")),
            MetadataReference.CreateFromFile(Path.Combine(runtimeDir, "System.Collections.dll")),
            MetadataReference.CreateFromFile(Path.Combine(runtimeDir, "System.ComponentModel.dll")),
            MetadataReference.CreateFromFile(typeof(global::Autoredi.Attributes.AutorediAttribute).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(IServiceCollection).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(ServiceCollection).Assembly.Location),
        };

        var tree = CSharpSyntaxTree.ParseText(UserSourceClasses, path: "UserSource.cs");

        _compilation = CSharpCompilation.Create(
            "AutorediGeneratorBench",
            [tree],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    }

    [Benchmark]
    public GeneratorDriver ColdRun() =>
        CSharpGeneratorDriver.Create(new global::Autoredi.Generators.AutorediGenerator())
            .RunGenerators(_compilation);
}
