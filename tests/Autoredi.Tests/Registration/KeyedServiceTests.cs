namespace Autoredi.Tests.Registration;

/// <summary>
/// Keyed descriptors: key matching, key escaping, keyed lifetimes, keyed self-registration.
/// </summary>
public class KeyedServiceTests
{
    [Test]
    [Arguments(ServiceKeys.Email, typeof(TestEmailSender))]
    [Arguments(ServiceKeys.Sms, typeof(TestSmsSender))]
    [Arguments(ServiceKeys.Push, typeof(TestPushSender))]
    public async Task When_ResolvingKeyedService_Should_ReturnImplementationForThatKey(string key, Type expectedType)
    {
        //Arrange
        var services = new ServiceCollection();
        services.AddAutorediServices();
        using var provider = services.BuildServiceProvider();

        //Act
        var sender = provider.GetKeyedService<ITestMessageSender>(key);

        //Assert
        await Assert.That(sender).IsOfType(expectedType);
    }

    [Test]
    public async Task When_ResolvingUnknownKey_Should_ReturnNull()
    {
        //Arrange
        var services = new ServiceCollection();
        services.AddAutorediServices();
        using var provider = services.BuildServiceProvider();

        //Act
        var sender = provider.GetKeyedService<ITestMessageSender>("invalid-key");

        //Assert
        await Assert.That(sender).IsNull();
    }

    [Test]
    public async Task When_ResolvingSpecialCharacterKey_Should_ReturnRegisteredService()
    {
        //Arrange
        var services = new ServiceCollection();
        services.AddAutorediServices();
        using var provider = services.BuildServiceProvider();

        //Act
        var service = provider.GetKeyedService<ISpecialKeyService>("quote\"and\\slash");

        //Assert
        await Assert.That(service).IsNotNull();
        await Assert.That(service!.Handle()).IsEqualTo("special");
    }

    [Test]
    public async Task When_ResolvingScopedKeyedServiceTwiceInOneScope_Should_ReturnSameInstance()
    {
        //Arrange
        var services = new ServiceCollection();
        services.AddAutorediServices();
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        //Act
        var first = scope.ServiceProvider.GetRequiredKeyedService<IScopedKeyedService>("scoped-a");
        var second = scope.ServiceProvider.GetRequiredKeyedService<IScopedKeyedService>("scoped-a");

        //Assert
        await Assert.That(first.Id).IsEqualTo(second.Id);
    }

    [Test]
    public async Task When_ResolvingTransientKeyedServiceTwice_Should_ReturnDifferentInstances()
    {
        //Arrange
        var services = new ServiceCollection();
        services.AddAutorediServices();
        using var provider = services.BuildServiceProvider();

        //Act
        var first = provider.GetRequiredKeyedService<IScopedKeyedService>("transient-b");
        var second = provider.GetRequiredKeyedService<IScopedKeyedService>("transient-b");

        //Assert
        await Assert.That(first.Id).IsNotEqualTo(second.Id);
    }

    [Test]
    public async Task When_ResolvingKeyedSelfRegistration_Should_ReturnInstance()
    {
        //Arrange
        var services = new ServiceCollection();
        services.AddAutorediServices();
        using var provider = services.BuildServiceProvider();

        //Act
        var service = provider.GetKeyedService<KeyedSelfService>("self-keyed");

        //Assert
        await Assert.That(service).IsNotNull();
    }
}
