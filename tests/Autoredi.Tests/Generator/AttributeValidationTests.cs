namespace Autoredi.Tests.Generator;

/// <summary>
/// Attribute-argument validation: every invalid shape reports its diagnostic and emits no
/// broken registration.
/// </summary>
public class AttributeValidationTests
{
    [Test]
    public async Task When_ServiceTypeIsNotInterface_Should_ReportAutoredi011()
    {
        //Arrange
        var (diagnostics, _) = GeneratorTestHarness.Run("""
            namespace Probe;

            public class NotAnInterface { }

            [global::Autoredi.Attributes.Autoredi(
                Microsoft.Extensions.DependencyInjection.ServiceLifetime.Transient,
                typeof(NotAnInterface))]
            public class Handler { }
            """);

        //Act
        var reported = GeneratorTestHarness.HasDiagnostic(diagnostics, "AUTOREDI011");

        //Assert
        await Assert.That(reported).IsTrue();
        await Assert.That(GeneratorTestHarness.HasCompilationErrors(diagnostics)).IsFalse();
    }

    [Test]
    public async Task When_InterfaceIsNotImplemented_Should_ReportAutoredi007()
    {
        //Arrange
        var (diagnostics, _) = GeneratorTestHarness.Run("""
            namespace Probe;

            public interface IMissing { }

            [global::Autoredi.Attributes.Autoredi(
                Microsoft.Extensions.DependencyInjection.ServiceLifetime.Transient,
                typeof(IMissing))]
            public class Broken { }
            """);

        //Act
        var reported = GeneratorTestHarness.HasDiagnostic(diagnostics, "AUTOREDI007");

        //Assert
        await Assert.That(reported).IsTrue();
        await Assert.That(GeneratorTestHarness.HasCompilationErrors(diagnostics)).IsFalse();
    }

    [Test]
    public async Task When_LifetimeIsOutOfRange_Should_ReportAutoredi010()
    {
        //Arrange
        var (diagnostics, sources) = GeneratorTestHarness.Run("""
            namespace Probe;

            [global::Autoredi.Attributes.Autoredi((Microsoft.Extensions.DependencyInjection.ServiceLifetime)42)]
            public class Weird { }
            """);

        //Act
        var reported = GeneratorTestHarness.HasDiagnostic(diagnostics, "AUTOREDI010");
        var located = GeneratorTestHarness.HasLocatedDiagnostic(diagnostics, "AUTOREDI010");

        //Assert
        await Assert.That(reported).IsTrue();
        await Assert.That(located).IsTrue();
        await Assert.That(GeneratorTestHarness.SourceContains(sources, "global::Probe.Weird")).IsFalse();
    }

    [Test]
    [Arguments("public abstract class Bad { }", "is abstract")]
    [Arguments("public static class Bad { }", "is static")]
    [Arguments("public struct Bad { }", "is not a class")]
    [Arguments("public class Bad { private Bad() { } }", "has no public constructor")]
    [Arguments("public class Bad<T> { }", "is generic")]
    public async Task When_ImplementationTypeIsInvalid_Should_ReportAutoredi012(string declaration, string reason)
    {
        //Arrange
        var (diagnostics, sources) = GeneratorTestHarness.Run($$"""
            namespace Probe;

            [global::Autoredi.Attributes.Autoredi]
            {{declaration}}
            """);

        //Act
        var reported = GeneratorTestHarness.HasDiagnostic(diagnostics, "AUTOREDI012");
        var message = diagnostics.First(diagnostic => diagnostic.Id == "AUTOREDI012").GetMessage();

        //Assert
        await Assert.That(reported).IsTrue();
        await Assert.That(message).Contains(reason);
        await Assert.That(GeneratorTestHarness.SourceContains(sources, "global::Probe.Bad")).IsFalse();
    }

    [Test]
    public async Task When_ImplementationIsNestedInGenericType_Should_ReportAutoredi012()
    {
        //Arrange
        var (diagnostics, _) = GeneratorTestHarness.Run("""
            namespace Probe;

            public class Outer<T>
            {
                [global::Autoredi.Attributes.Autoredi]
                public class Inner { }
            }
            """);

        //Act
        var reported = GeneratorTestHarness.HasDiagnostic(diagnostics, "AUTOREDI012");

        //Assert
        await Assert.That(reported).IsTrue();
        await Assert.That(GeneratorTestHarness.HasCompilationErrors(diagnostics)).IsFalse();
    }

    [Test]
    public async Task When_InterfaceIsPrivateNested_Should_ReportAutoredi024()
    {
        //Arrange
        var (diagnostics, _) = GeneratorTestHarness.Run("""
            namespace Probe;

            public class Outer
            {
                private interface ISecret { }

                [global::Autoredi.Attributes.Autoredi(
                    Microsoft.Extensions.DependencyInjection.ServiceLifetime.Singleton,
                    typeof(ISecret))]
                public class Store : ISecret { }
            }
            """);

        //Act
        var reported = GeneratorTestHarness.HasDiagnostic(diagnostics, "AUTOREDI024");

        //Assert
        await Assert.That(reported).IsTrue();
        await Assert.That(GeneratorTestHarness.HasCompilationErrors(diagnostics)).IsFalse();
    }

    [Test]
    public async Task When_InterfaceIsFileLocal_Should_ReportAutoredi024()
    {
        //Arrange
        var (diagnostics, _) = GeneratorTestHarness.Run("""
            namespace Probe;

            file interface ILocal { }

            [global::Autoredi.Attributes.Autoredi(
                Microsoft.Extensions.DependencyInjection.ServiceLifetime.Singleton,
                typeof(ILocal))]
            public class Store : ILocal { }
            """);

        //Act
        var reported = GeneratorTestHarness.HasDiagnostic(diagnostics, "AUTOREDI024");

        //Assert
        await Assert.That(reported).IsTrue();
        await Assert.That(GeneratorTestHarness.HasCompilationErrors(diagnostics)).IsFalse();
    }

    [Test]
    public async Task When_InterfaceIsInternalInSameAssembly_Should_RegisterIt()
    {
        //Arrange
        var (diagnostics, sources) = GeneratorTestHarness.Run("""
            namespace Probe;

            internal interface IInternal { }

            [global::Autoredi.Attributes.Autoredi(
                Microsoft.Extensions.DependencyInjection.ServiceLifetime.Singleton,
                typeof(IInternal))]
            internal class Store : IInternal { }
            """);

        //Act
        var reported = GeneratorTestHarness.HasDiagnostic(diagnostics, "AUTOREDI024");
        var emitted = GeneratorTestHarness.SourceContains(
            sources,
            "ServiceDescriptor.Singleton<global::Probe.IInternal, global::Probe.Store>()");

        //Assert
        await Assert.That(reported).IsFalse();
        await Assert.That(emitted).IsTrue();
        await Assert.That(GeneratorTestHarness.HasCompilationErrors(diagnostics)).IsFalse();
    }
}
