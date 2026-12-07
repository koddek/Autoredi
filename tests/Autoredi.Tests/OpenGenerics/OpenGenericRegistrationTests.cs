using Samples.Common.Models;

namespace Autoredi.Tests.OpenGenerics;

/// <summary>
/// Open generic registrations (<c>typeof(IFoo&lt;&gt;)</c>) resolved through the generated extension class.
/// </summary>
public class OpenGenericRegistrationTests
{
    [Test]
    public async Task When_ResolvingClosedConstruction_Should_ReturnLastRegisteredImplementation()
    {
        //Arrange
        var services = new ServiceCollection();
        services.AddAutorediServices();
        using var provider = services.BuildServiceProvider();

        //Act
        var repo = provider.GetRequiredService<IOpenRepo<User>>();

        //Assert
        await Assert.That(repo).IsOfType(typeof(OpenRepo<User>));
    }

    [Test]
    public async Task When_ResolvingEnumerable_Should_KeepEveryOpenGenericImplementation()
    {
        //Arrange
        var services = new ServiceCollection();
        services.AddAutorediServices();
        using var provider = services.BuildServiceProvider();

        //Act
        var repos = provider.GetServices<IOpenRepo<User>>().ToList();

        //Assert
        await Assert.That(repos.Count).IsEqualTo(2);
        await Assert.That(repos.Any(repo => repo is OpenRepo<User>)).IsTrue();
        await Assert.That(repos.Any(repo => repo is AuditedOpenRepo<User>)).IsTrue();
    }

    [Test]
    public async Task When_ResolvingKeyedOpenGeneric_Should_ReturnKeyedImplementation()
    {
        //Arrange
        var services = new ServiceCollection();
        services.AddAutorediServices();
        using var provider = services.BuildServiceProvider();

        //Act
        var repo = provider.GetKeyedService<IOpenRepo<User>>(ServiceKeys.Email);

        //Assert
        await Assert.That(repo).IsOfType(typeof(KeyedOpenRepo<User>));
    }

    [Test]
    public async Task When_GeneratedMethodRunsTwice_Should_NotDuplicateOpenGenericDescriptors()
    {
        //Arrange
        var services = new ServiceCollection();
        services.AddAutorediServices();
        services.AddAutorediServices();
        using var provider = services.BuildServiceProvider();

        //Act
        var repos = provider.GetServices<IOpenRepo<User>>().ToList();

        //Assert
        await Assert.That(repos.Count).IsEqualTo(2);
    }

    [Test]
    public async Task When_ManualOpenGenericRegistrationExists_Should_NotDuplicateIt()
    {
        //Arrange
        var services = new ServiceCollection();
        services.AddScoped(typeof(IOpenRepo<>), typeof(OpenRepo<>));

        //Act
        services.AddAutorediServices();
        var descriptors = services
            .Where(descriptor => descriptor.ServiceType == typeof(IOpenRepo<>) && descriptor.ImplementationType == typeof(OpenRepo<>))
            .ToList();

        //Assert
        await Assert.That(descriptors.Count).IsEqualTo(1);
    }
}
