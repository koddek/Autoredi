namespace Autoredi.Tests.Registration;

/// <summary>
/// Lifetime behavior of the descriptors the generator emits for self-registrations.
/// </summary>
public class LifetimeTests
{
    [Test]
    public async Task When_ResolvingSingletonTwice_Should_ReturnSameInstance()
    {
        //Arrange
        var services = new ServiceCollection();
        services.AddAutorediServices();
        using var provider = services.BuildServiceProvider();

        //Act
        var first = provider.GetRequiredService<TestSettings>();
        var second = provider.GetRequiredService<TestSettings>();

        //Assert
        await Assert.That(ReferenceEquals(first, second)).IsTrue();
    }

    [Test]
    public async Task When_ResolvingTransientTwice_Should_ReturnDifferentInstances()
    {
        //Arrange
        var services = new ServiceCollection();
        services.AddAutorediServices();
        using var provider = services.BuildServiceProvider();

        //Act
        var first = provider.GetRequiredService<ITestLogService>();
        var second = provider.GetRequiredService<ITestLogService>();

        //Assert
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
    }

    [Test]
    public async Task When_ResolvingScopedTwiceInOneScope_Should_ReturnSameInstance()
    {
        //Arrange
        var services = new ServiceCollection();
        services.AddAutorediServices();
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        //Act
        var first = scope.ServiceProvider.GetRequiredService<ITestSessionService>();
        var second = scope.ServiceProvider.GetRequiredService<ITestSessionService>();

        //Assert
        await Assert.That(first.SessionId).IsEqualTo(second.SessionId);
    }

    [Test]
    public async Task When_ResolvingScopedAcrossScopes_Should_ReturnDifferentInstances()
    {
        //Arrange
        var services = new ServiceCollection();
        services.AddAutorediServices();
        using var provider = services.BuildServiceProvider();

        //Act
        using var scope1 = provider.CreateScope();
        using var scope2 = provider.CreateScope();
        var first = scope1.ServiceProvider.GetRequiredService<ITestSessionService>();
        var second = scope2.ServiceProvider.GetRequiredService<ITestSessionService>();

        //Assert
        await Assert.That(first.SessionId).IsNotEqualTo(second.SessionId);
    }
}
