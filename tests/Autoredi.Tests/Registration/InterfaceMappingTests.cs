namespace Autoredi.Tests.Registration;

/// <summary>
/// Mapping semantics between a decorated class and the service types it is registered against.
/// </summary>
public class InterfaceMappingTests
{
    [Test]
    public async Task When_ResolvingInterface_Should_ReturnMappedImplementation()
    {
        //Arrange
        var services = new ServiceCollection();
        services.AddAutorediServices();
        using var provider = services.BuildServiceProvider();

        //Act
        var service = provider.GetRequiredService<ITestLogService>();

        //Assert
        await Assert.That(service).IsOfType(typeof(TestLogService));
    }

    [Test]
    public async Task When_InterfaceIsRequested_Should_NotRegisterImplementationItself()
    {
        //Arrange
        var services = new ServiceCollection();
        services.AddAutorediServices();
        using var provider = services.BuildServiceProvider();

        //Act
        var mapped = provider.GetService<ISelfCheck>();
        var self = provider.GetService<SelfCheckImpl>();

        //Assert
        await Assert.That(mapped).IsOfType(typeof(SelfCheckImpl));
        await Assert.That(self).IsNull();
    }

    [Test]
    public async Task When_OneClassServesTwoInterfaces_Should_RegisterEach()
    {
        //Arrange
        var services = new ServiceCollection();
        services.AddAutorediServices();
        using var provider = services.BuildServiceProvider();

        //Act
        var audit = provider.GetRequiredService<IAuditTrail>();
        var telemetry = provider.GetRequiredService<ITelemetrySink>();

        //Assert
        await Assert.That(audit).IsOfType(typeof(CompositeAuditor));
        await Assert.That(telemetry).IsOfType(typeof(CompositeAuditor));
    }

    [Test]
    public async Task When_MultipleImplementationsExist_Should_KeepEveryImplementation()
    {
        //Arrange
        var services = new ServiceCollection();
        services.AddAutorediServices();
        using var provider = services.BuildServiceProvider();

        //Act
        var generators = provider.GetServices<IReportGenerator>().ToList();

        //Assert
        await Assert.That(generators.Count).IsEqualTo(2);
        await Assert.That(generators.OfType<PdfReportGenerator>().Any()).IsTrue();
        await Assert.That(generators.OfType<CsvReportGenerator>().Any()).IsTrue();
    }

    [Test]
    public async Task When_GeneratedMethodRunsTwice_Should_NotDuplicateImplementations()
    {
        //Arrange
        var services = new ServiceCollection();
        services.AddAutorediServices();
        services.AddAutorediServices();
        using var provider = services.BuildServiceProvider();

        //Act
        var generators = provider.GetServices<IReportGenerator>().ToList();

        //Assert
        await Assert.That(generators.Count).IsEqualTo(2);
    }
}
