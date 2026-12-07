namespace Autoredi.Tests.Generator;

/// <summary>
/// Name generation: identifier sanitization, namespace escaping, XML-doc escaping, and
/// collisions between generated method names.
/// </summary>
public class NamingAndCollisionTests
{
    [Test]
    public async Task When_GroupNameNeedsSanitizing_Should_WarnAutoredi018()
    {
        //Arrange
        var (diagnostics, sources) = GeneratorTestHarness.Run("""
            namespace Probe;

            [global::Autoredi.Attributes.Autoredi(Group = "my-group")]
            public class Grouped { }
            """);

        //Act
        var warned = GeneratorTestHarness.HasDiagnostic(diagnostics, "AUTOREDI018");
        var sanitized = GeneratorTestHarness.SourceContains(sources, "AddAutorediServicesMyGroup");

        //Assert
        await Assert.That(warned).IsTrue();
        await Assert.That(sanitized).IsTrue();
    }

    [Test]
    public async Task When_GroupNameIsCamelCase_Should_NotWarn()
    {
        //Arrange
        var (diagnostics, sources) = GeneratorTestHarness.Run("""
            namespace Probe;

            [global::Autoredi.Attributes.Autoredi(Group = "myGroup")]
            public class Grouped { }
            """);

        //Act
        var warned = GeneratorTestHarness.HasDiagnostic(diagnostics, "AUTOREDI018");
        var method = GeneratorTestHarness.SourceContains(sources, "AddAutorediServicesMyGroup");

        //Assert
        await Assert.That(warned).IsFalse();
        await Assert.That(method).IsTrue();
    }

    [Test]
    public async Task When_GroupNameIsAll_Should_ReportAutoredi023AndSkipGroup()
    {
        //Arrange
        var (diagnostics, sources) = GeneratorTestHarness.Run("""
            namespace Probe;

            [global::Autoredi.Attributes.Autoredi(Group = "All")]
            public class Clashing { }
            """);

        //Act
        var reported = GeneratorTestHarness.HasDiagnostic(diagnostics, "AUTOREDI023");
        var groupMethod = sources["AutorediServices.g.cs"].Contains(
            "public static IServiceCollection AddAutorediServicesAll(",
            StringComparison.Ordinal);

        //Assert
        await Assert.That(reported).IsTrue();
        await Assert.That(groupMethod).IsFalse();
    }

    [Test]
    public async Task When_GroupNameEqualsAssemblyFragment_Should_KeepAssemblyMethod()
    {
        //Arrange
        var (diagnostics, sources) = GeneratorTestHarness.Run("""
            namespace Probe;

            [global::Autoredi.Attributes.Autoredi(Group = "Probe")]
            public class Grouped { }
            """);

        //Act
        var reported = GeneratorTestHarness.HasDiagnostic(diagnostics, "AUTOREDI023");
        var occurrences = CountOccurrences(
            sources["AutorediServices.g.cs"],
            "public static IServiceCollection AddAutorediServicesProbe(");

        //Assert
        await Assert.That(reported).IsTrue();
        await Assert.That(occurrences).IsEqualTo(1);
        await Assert.That(GeneratorTestHarness.HasCompilationErrors(diagnostics)).IsFalse();
    }

    [Test]
    public async Task When_AssemblyNameIsAll_Should_UseAllAssemblyFallback()
    {
        //Arrange
        var (diagnostics, sources) = GeneratorTestHarness.Run("""
            namespace Probe;

            [global::Autoredi.Attributes.Autoredi]
            public class Service { }
            """, "All", executable: true);

        //Act
        var reported = GeneratorTestHarness.HasDiagnostic(diagnostics, "AUTOREDI023");
        var fallback = sources["AutorediServices.g.cs"].Contains("AddAutorediServicesAllAssembly", StringComparison.Ordinal);
        var aggregator = sources["AutorediServices.All.g.cs"].Contains("AddAutorediServicesAllAssembly(services);", StringComparison.Ordinal);

        //Assert
        await Assert.That(reported).IsFalse();
        await Assert.That(fallback).IsTrue();
        await Assert.That(aggregator).IsTrue();
        await Assert.That(GeneratorTestHarness.HasCompilationErrors(diagnostics)).IsFalse();
    }

    [Test]
    public async Task When_GroupNameEqualsFallbackAssemblyMethod_Should_KeepAssemblyMethod()
    {
        //Arrange
        var (diagnostics, sources) = GeneratorTestHarness.Run("""
            namespace Probe;

            [global::Autoredi.Attributes.Autoredi(Group = "AllAssembly")]
            public class Grouped { }
            """, "All");

        //Act
        var reported = GeneratorTestHarness.HasDiagnostic(diagnostics, "AUTOREDI023");
        var occurrences = CountOccurrences(
            sources["AutorediServices.g.cs"],
            "public static IServiceCollection AddAutorediServicesAllAssembly(");

        //Assert
        await Assert.That(reported).IsTrue();
        await Assert.That(occurrences).IsEqualTo(1);
        await Assert.That(GeneratorTestHarness.HasCompilationErrors(diagnostics)).IsFalse();
    }

    [Test]
    public async Task When_AssemblyNameHasPunctuation_Should_EscapeNamespace()
    {
        //Arrange
        var (diagnostics, sources) = GeneratorTestHarness.Run("""
            namespace Probe;

            [global::Autoredi.Attributes.Autoredi]
            public class Service { }
            """, "Probe-Assembly", executable: true);

        //Act
        var escaped = sources["AutorediServices.g.cs"].Contains("namespace Probe_u002d_Assembly.Autoredi;", StringComparison.Ordinal);
        var aggregator = sources["AutorediServices.All.g.cs"].Contains(
            "global::Probe_u002d_Assembly.Autoredi.AutorediServiceCollectionExtensions",
            StringComparison.Ordinal);

        //Assert
        await Assert.That(escaped).IsTrue();
        await Assert.That(aggregator).IsTrue();
        await Assert.That(GeneratorTestHarness.HasCompilationErrors(diagnostics)).IsFalse();
    }

    [Test]
    public async Task When_GroupNameContainsXmlMarkup_Should_EscapeDocComment()
    {
        //Arrange
        var (diagnostics, sources) = GeneratorTestHarness.Run("""
            namespace Probe;

            [global::Autoredi.Attributes.Autoredi(Group = "safe&<value>")]
            public class Grouped { }
            """);

        //Act
        var source = sources["AutorediServices.g.cs"];

        //Assert
        await Assert.That(source).Contains("&amp;");
        await Assert.That(source).Contains("&lt;");
        await Assert.That(source).Contains("&gt;");
        await Assert.That(GeneratorTestHarness.HasCompilationErrors(diagnostics)).IsFalse();
    }

    [Test]
    public async Task When_GroupNameContainsLineSeparator_Should_EscapeDocComment()
    {
        //Arrange
        var (diagnostics, sources) = GeneratorTestHarness.Run("""
            namespace Probe;

            [global::Autoredi.Attributes.Autoredi(Group = "line\u2028break")]
            public class Grouped { }
            """);

        //Act
        var source = sources["AutorediServices.g.cs"];

        //Assert
        await Assert.That(source.Contains('\u2028')).IsFalse();
        await Assert.That(GeneratorTestHarness.HasCompilationErrors(diagnostics)).IsFalse();
    }

    private static int CountOccurrences(string source, string value) =>
        source.Split(value, StringSplitOptions.None).Length - 1;
}
