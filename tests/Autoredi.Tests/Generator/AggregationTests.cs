namespace Autoredi.Tests.Generator;

/// <summary>
/// The cross-assembly aggregator: which referenced assemblies contribute, which are skipped,
/// and the order the generated AddAutorediServicesAll calls them in.
/// </summary>
public class AggregationTests
{
    [Test]
    public async Task When_CompilationIsALibrary_Should_NotEmitAggregator()
    {
        //Arrange
        const string source = """
            namespace Probe;

            [global::Autoredi.Attributes.Autoredi]
            public class Service { }
            """;

        //Act
        var (diagnostics, sources) = GeneratorTestHarness.Run(source);

        //Assert
        await Assert.That(GeneratorTestHarness.HasCompilationErrors(diagnostics)).IsFalse();
        await Assert.That(sources.ContainsKey("AutorediServices.All.g.cs")).IsFalse();
    }

    [Test]
    public async Task When_ReferencedAssemblyContributes_Should_CallItFromTheAggregator()
    {
        //Arrange
        var contributor = GeneratorTestHarness.CompileLibrary("Contributor", """
            namespace Contributor.Autoredi;

            public static class AutorediServiceCollectionExtensions
            {
                public static Microsoft.Extensions.DependencyInjection.IServiceCollection
                    AddAutorediServicesContributor(
                        this Microsoft.Extensions.DependencyInjection.IServiceCollection services) => services;
            }
            """);

        //Act
        var (diagnostics, sources) = GeneratorTestHarness.Run("""
            namespace Probe;

            [global::Autoredi.Attributes.Autoredi]
            public class Service { }
            """, executable: true, extraReferences: [contributor]);

        //Assert
        await Assert.That(GeneratorTestHarness.HasCompilationErrors(diagnostics)).IsFalse();
        await Assert.That(sources["AutorediServices.All.g.cs"]).Contains(
            "global::Contributor.Autoredi.AutorediServiceCollectionExtensions.AddAutorediServicesContributor(services);");
    }

    [Test]
    public async Task When_ReferencedAssemblyHasMarkerButNoMethod_Should_WarnAutoredi025AndSkipIt()
    {
        //Arrange
        var contributor = GeneratorTestHarness.CompileLibrary("Contributor", """
            namespace Contributor.Autoredi;

            public static class AutorediServiceCollectionExtensions { }
            """);

        //Act
        var (diagnostics, sources) = GeneratorTestHarness.Run("""
            namespace Probe;

            [global::Autoredi.Attributes.Autoredi]
            public class Service { }
            """, executable: true, extraReferences: [contributor]);

        //Assert
        await Assert.That(GeneratorTestHarness.HasDiagnostic(diagnostics, "AUTOREDI025")).IsTrue();
        await Assert.That(sources["AutorediServices.All.g.cs"]).DoesNotContain(
            "Contributor.Autoredi.AutorediServiceCollectionExtensions.AddAutorediServices");
    }

    [Test]
    public async Task When_MultipleAssembliesContribute_Should_RegisterThemAlphabeticallyThenSelfLast()
    {
        //Arrange
        var beta = GeneratorTestHarness.CompileLibrary("Beta", ContributorSource("Beta"));
        var alpha = GeneratorTestHarness.CompileLibrary("Alpha", ContributorSource("Alpha"));

        //Act
        var (diagnostics, sources) = GeneratorTestHarness.Run("""
            namespace Probe;

            [global::Autoredi.Attributes.Autoredi]
            public class Service { }
            """, executable: true, extraReferences: [beta, alpha]);

        //Assert
        var source = sources["AutorediServices.All.g.cs"];
        var alphaIndex = source.IndexOf("AddAutorediServicesAlpha(services);", StringComparison.Ordinal);
        var betaIndex = source.IndexOf("AddAutorediServicesBeta(services);", StringComparison.Ordinal);
        var selfIndex = source.IndexOf("AddAutorediServicesProbe(services);", StringComparison.Ordinal);

        await Assert.That(GeneratorTestHarness.HasCompilationErrors(diagnostics)).IsFalse();
        await Assert.That(alphaIndex).IsGreaterThanOrEqualTo(0);
        await Assert.That(alphaIndex).IsLessThan(betaIndex);
        await Assert.That(betaIndex).IsLessThan(selfIndex);
    }

    private static string ContributorSource(string assemblyName) => $$"""
        namespace {{assemblyName}}.Autoredi;

        public static class AutorediServiceCollectionExtensions
        {
            public static Microsoft.Extensions.DependencyInjection.IServiceCollection
                AddAutorediServices{{assemblyName}}(
                    this Microsoft.Extensions.DependencyInjection.IServiceCollection services) => services;
        }
        """;
}
