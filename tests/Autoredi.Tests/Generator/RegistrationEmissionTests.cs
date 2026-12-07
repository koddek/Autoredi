namespace Autoredi.Tests.Generator;

/// <summary>
/// What the generator emits for each valid registration shape: MEDI calls, descriptor
/// guards, keyed literals, open generics, and priority order.
/// </summary>
public class RegistrationEmissionTests
{
    private const string Main = "AutorediServices.g.cs";

    [Test]
    public async Task When_SelfRegistration_Should_EmitTryAdd()
    {
        //Arrange
        var (diagnostics, sources) = GeneratorTestHarness.Run("""
            namespace Probe;

            [global::Autoredi.Attributes.Autoredi(Microsoft.Extensions.DependencyInjection.ServiceLifetime.Singleton)]
            public class Config { }
            """);

        //Act
        var emitted = GeneratorTestHarness.SourceContains(sources, "services.TryAddSingleton<global::Probe.Config>();");

        //Assert
        await Assert.That(emitted).IsTrue();
        await Assert.That(sources.ContainsKey(Main)).IsTrue();
        await Assert.That(GeneratorTestHarness.HasCompilationErrors(diagnostics)).IsFalse();
    }

    [Test]
    public async Task When_InterfaceRequested_Should_EmitGuardedDescriptor()
    {
        //Arrange
        var (diagnostics, sources) = GeneratorTestHarness.Run("""
            namespace Probe;

            public interface IFoo { }

            [global::Autoredi.Attributes.Autoredi(
                Microsoft.Extensions.DependencyInjection.ServiceLifetime.Scoped,
                typeof(IFoo))]
            public class FooImpl : IFoo { }
            """);

        //Act
        var descriptor = GeneratorTestHarness.SourceContains(
            sources,
            "TryAddAutorediDescriptor(services, autorediIndex, ServiceDescriptor.Scoped<global::Probe.IFoo, global::Probe.FooImpl>());");
        var helper = GeneratorTestHarness.SourceContains(sources, "private static void TryAddAutorediDescriptor(");

        //Assert
        await Assert.That(descriptor).IsTrue();
        await Assert.That(helper).IsTrue();
        await Assert.That(GeneratorTestHarness.HasCompilationErrors(diagnostics)).IsFalse();
    }

    [Test]
    public async Task When_MultipleServiceTypesRequested_Should_EmitOneDescriptorPerType()
    {
        //Arrange
        var (diagnostics, sources) = GeneratorTestHarness.Run("""
            namespace Probe;

            public interface IRepo { }
            public interface ICache { }

            [global::Autoredi.Attributes.Autoredi(
                Microsoft.Extensions.DependencyInjection.ServiceLifetime.Singleton,
                typeof(IRepo),
                typeof(ICache))]
            public class Store : IRepo, ICache { }
            """);

        //Act
        var repo = GeneratorTestHarness.SourceContains(
            sources,
            "ServiceDescriptor.Singleton<global::Probe.IRepo, global::Probe.Store>()");
        var cache = GeneratorTestHarness.SourceContains(
            sources,
            "ServiceDescriptor.Singleton<global::Probe.ICache, global::Probe.Store>()");
        var self = GeneratorTestHarness.SourceContains(sources, "TryAddSingleton<global::Probe.Store>()");

        //Assert
        await Assert.That(repo).IsTrue();
        await Assert.That(cache).IsTrue();
        await Assert.That(self).IsFalse();
        await Assert.That(GeneratorTestHarness.HasCompilationErrors(diagnostics)).IsFalse();
    }

    [Test]
    public async Task When_DuplicateServiceTypesRequested_Should_EmitOneDescriptor()
    {
        //Arrange
        var (diagnostics, sources) = GeneratorTestHarness.Run("""
            namespace Probe;

            public interface IFoo { }

            [global::Autoredi.Attributes.Autoredi(
                Microsoft.Extensions.DependencyInjection.ServiceLifetime.Singleton,
                typeof(IFoo),
                typeof(IFoo))]
            public class Store : IFoo { }
            """);

        //Act
        const string descriptor =
            "TryAddAutorediDescriptor(services, autorediIndex, ServiceDescriptor.Singleton<global::Probe.IFoo, global::Probe.Store>());";
        var occurrences = sources[Main].Split(descriptor, StringSplitOptions.None).Length - 1;

        //Assert
        await Assert.That(occurrences).IsEqualTo(2); // default method + assembly-wide method
        await Assert.That(GeneratorTestHarness.HasCompilationErrors(diagnostics)).IsFalse();
    }

    [Test]
    public async Task When_KeyHasSpecialCharacters_Should_EscapeLiteral()
    {
        //Arrange
        var (_, sources) = GeneratorTestHarness.Run("""
            namespace Probe;

            public interface ISender { }

            [global::Autoredi.Attributes.Autoredi(
                Microsoft.Extensions.DependencyInjection.ServiceLifetime.Transient,
                typeof(ISender),
                ServiceKey = "quote\"and\\slash")]
            public class Sender : ISender { }
            """);

        //Act
        var escaped = GeneratorTestHarness.SourceContains(
            sources,
            "ServiceDescriptor.KeyedTransient<global::Probe.ISender, global::Probe.Sender>(\"quote\\\"and\\\\slash\")");

        //Assert
        await Assert.That(escaped).IsTrue();
    }

    [Test]
    public async Task When_OpenGenericRequested_Should_EmitOpenDescriptor()
    {
        //Arrange
        var (diagnostics, sources) = GeneratorTestHarness.Run("""
            namespace Probe;

            public interface IRepo<T> { }

            [global::Autoredi.Attributes.Autoredi(
                Microsoft.Extensions.DependencyInjection.ServiceLifetime.Scoped,
                typeof(IRepo<>))]
            public class Repo<T> : IRepo<T> { }
            """);

        //Act
        var emitted = GeneratorTestHarness.SourceContains(
            sources,
            "ServiceDescriptor.Scoped(typeof(global::Probe.IRepo<>), typeof(global::Probe.Repo<>))");

        //Assert
        await Assert.That(emitted).IsTrue();
        await Assert.That(GeneratorTestHarness.HasCompilationErrors(diagnostics)).IsFalse();
    }

    [Test]
    public async Task When_KeyedOpenGenericRequested_Should_EmitKeyedOpenDescriptor()
    {
        //Arrange
        var (diagnostics, sources) = GeneratorTestHarness.Run("""
            namespace Probe;

            public interface IRepo<T> { }

            [global::Autoredi.Attributes.Autoredi(
                Microsoft.Extensions.DependencyInjection.ServiceLifetime.Singleton,
                typeof(IRepo<>),
                ServiceKey = "sql")]
            public class Repo<T> : IRepo<T> { }
            """);

        //Act
        var emitted = GeneratorTestHarness.SourceContains(
            sources,
            "ServiceDescriptor.KeyedSingleton(typeof(global::Probe.IRepo<>), \"sql\", typeof(global::Probe.Repo<>))");

        //Assert
        await Assert.That(emitted).IsTrue();
        await Assert.That(GeneratorTestHarness.HasCompilationErrors(diagnostics)).IsFalse();
    }

    [Test]
    public async Task When_OpenAndClosedTypesMixed_Should_ReportAutoredi012()
    {
        //Arrange
        var (diagnostics, _) = GeneratorTestHarness.Run("""
            namespace Probe;

            public interface IRepo<T> { }
            public interface ICache { }

            [global::Autoredi.Attributes.Autoredi(
                Microsoft.Extensions.DependencyInjection.ServiceLifetime.Scoped,
                typeof(IRepo<>),
                typeof(ICache))]
            public class Store<T> : IRepo<T>, ICache { }
            """);

        //Act
        var reported = GeneratorTestHarness.HasDiagnostic(diagnostics, "AUTOREDI012");

        //Assert
        await Assert.That(reported).IsTrue();
        await Assert.That(GeneratorTestHarness.HasCompilationErrors(diagnostics)).IsFalse();
    }

    [Test]
    public async Task When_OpenGenericArityMismatches_Should_ReportAutoredi027()
    {
        //Arrange
        var (diagnostics, _) = GeneratorTestHarness.Run("""
            namespace Probe;

            public interface IRepo<T> { }

            [global::Autoredi.Attributes.Autoredi(
                Microsoft.Extensions.DependencyInjection.ServiceLifetime.Scoped,
                typeof(IRepo<>))]
            public class Repo<A, B> : IRepo<A> { }
            """);

        //Act
        var reported = GeneratorTestHarness.HasDiagnostic(diagnostics, "AUTOREDI027");

        //Assert
        await Assert.That(reported).IsTrue();
        await Assert.That(GeneratorTestHarness.HasCompilationErrors(diagnostics)).IsFalse();
    }

    [Test]
    public async Task When_OpenGenericTypeParametersAreReordered_Should_ReportAutoredi027()
    {
        //Arrange
        var (diagnostics, _) = GeneratorTestHarness.Run("""
            namespace Probe;

            public interface IRepo<T1, T2> { }

            [global::Autoredi.Attributes.Autoredi(
                Microsoft.Extensions.DependencyInjection.ServiceLifetime.Scoped,
                typeof(IRepo<,>))]
            public class Repo<A, B> : IRepo<B, A> { }
            """);

        //Act
        var reported = GeneratorTestHarness.HasDiagnostic(diagnostics, "AUTOREDI027");

        //Assert
        await Assert.That(reported).IsTrue();
        await Assert.That(GeneratorTestHarness.HasCompilationErrors(diagnostics)).IsFalse();
    }

    [Test]
    public async Task When_OpenGenericIsNotImplemented_Should_ReportAutoredi007()
    {
        //Arrange
        var (diagnostics, _) = GeneratorTestHarness.Run("""
            namespace Probe;

            public interface IRepo<T> { }

            [global::Autoredi.Attributes.Autoredi(
                Microsoft.Extensions.DependencyInjection.ServiceLifetime.Scoped,
                typeof(IRepo<>))]
            public class Repo<T> { }
            """);

        //Act
        var reported = GeneratorTestHarness.HasDiagnostic(diagnostics, "AUTOREDI007");

        //Assert
        await Assert.That(reported).IsTrue();
        await Assert.That(GeneratorTestHarness.HasCompilationErrors(diagnostics)).IsFalse();
    }

    [Test]
    public async Task When_NonGenericImplementationRequestsOpenType_Should_ReportAutoredi027()
    {
        //Arrange
        var (diagnostics, _) = GeneratorTestHarness.Run("""
            namespace Probe;

            public interface IRepo<T> { }

            [global::Autoredi.Attributes.Autoredi(
                Microsoft.Extensions.DependencyInjection.ServiceLifetime.Scoped,
                typeof(IRepo<>))]
            public class Repo : IRepo<int> { }
            """);

        //Act
        var reported = GeneratorTestHarness.HasDiagnostic(diagnostics, "AUTOREDI027");

        //Assert
        await Assert.That(reported).IsTrue();
    }

    [Test]
    public async Task When_OpenGenericTypeIsNotInterface_Should_ReportAutoredi011()
    {
        //Arrange
        var (diagnostics, _) = GeneratorTestHarness.Run("""
            namespace Probe;

            [global::Autoredi.Attributes.Autoredi(
                Microsoft.Extensions.DependencyInjection.ServiceLifetime.Scoped,
                typeof(System.Collections.Generic.List<>))]
            public class Repo<T> : System.Collections.Generic.List<T> { }
            """);

        //Act
        var reported = GeneratorTestHarness.HasDiagnostic(diagnostics, "AUTOREDI011");

        //Assert
        await Assert.That(reported).IsTrue();
    }

    [Test]
    public async Task When_PrioritiesDiffer_Should_EmitAscending()
    {
        //Arrange
        var (_, sources) = GeneratorTestHarness.Run("""
            namespace Probe;

            [global::Autoredi.Attributes.Autoredi(Priority = 10)]
            public class High { }

            [global::Autoredi.Attributes.Autoredi(Priority = 100)]
            public class Highest { }

            [global::Autoredi.Attributes.Autoredi]
            public class Low { }
            """);

        //Act
        var source = sources[Main];
        var high = source.IndexOf("global::Probe.High>", StringComparison.Ordinal);
        var highest = source.IndexOf("global::Probe.Highest>", StringComparison.Ordinal);
        var low = source.IndexOf("global::Probe.Low>", StringComparison.Ordinal);

        //Assert
        await Assert.That(low).IsLessThan(high);
        await Assert.That(high).IsLessThan(highest);
    }

    [Test]
    public async Task When_GroupIsWhitespace_Should_RegisterAsUngrouped()
    {
        //Arrange
        var (diagnostics, sources) = GeneratorTestHarness.Run("""
            namespace Probe;

            [global::Autoredi.Attributes.Autoredi(
                Microsoft.Extensions.DependencyInjection.ServiceLifetime.Singleton,
                Group = " ")]
            public class Ungrouped { }
            """);

        //Act
        var ungrouped = GeneratorTestHarness.SourceContains(sources, "TryAddSingleton<global::Probe.Ungrouped>()");
        var groupMethod = GeneratorTestHarness.SourceContains(sources, "AddAutorediServicesDefault(");

        //Assert
        await Assert.That(ungrouped).IsTrue();
        await Assert.That(groupMethod).IsFalse();
        await Assert.That(GeneratorTestHarness.HasCompilationErrors(diagnostics)).IsFalse();
    }

    [Test]
    public async Task When_OnlySelfRegistrations_Should_NotEmitInterfaceHelper()
    {
        //Arrange
        var (diagnostics, sources) = GeneratorTestHarness.Run("""
            namespace Probe;

            [global::Autoredi.Attributes.Autoredi]
            public class Config { }
            """);

        //Act
        var helper = GeneratorTestHarness.SourceContains(sources, "TryAddAutorediDescriptor");

        //Assert
        await Assert.That(helper).IsFalse();
        await Assert.That(GeneratorTestHarness.HasCompilationErrors(diagnostics)).IsFalse();
    }

    [Test]
    public async Task When_DocumentationIsDiagnosed_Should_EmitResolvableCrefs()
    {
        //Arrange
        var (diagnostics, _) = GeneratorTestHarness.Run("""
            namespace Probe;

            [global::Autoredi.Attributes.Autoredi]
            public class Config { }
            """, executable: true, diagnoseDocumentation: true);

        //Act
        var brokenCref = diagnostics
            .Where(diagnostic => diagnostic.Id is "CS1574" or "CS1584")
            .Select(diagnostic => diagnostic.GetMessage())
            .ToList();

        //Assert
        await Assert.That(brokenCref).IsEmpty();
    }
}
