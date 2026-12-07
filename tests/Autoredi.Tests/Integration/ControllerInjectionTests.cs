namespace Autoredi.Tests.Integration;

/// <summary>
/// Generated registrations feed MEDI constructor injection (including keyed parameters).
/// </summary>
public class ControllerInjectionTests
{
    [Test]
    public async Task When_ResolvingController_Should_InjectKeyedSender()
    {
        //Arrange
        var services = new ServiceCollection();
        services.AddAutorediServices();
        using var provider = services.BuildServiceProvider();

        //Act
        var controller = provider.GetRequiredService<TestMessageController>();

        //Assert
        await Assert.That(controller.Sender).IsOfType(typeof(TestSmsSender));
    }

    [Test]
    public async Task When_ResolvingNestedController_Should_ReturnInstance()
    {
        //Arrange
        var services = new ServiceCollection();
        services.AddAutorediServices();
        using var provider = services.BuildServiceProvider();

        //Act
        var controller = provider.GetService<ControllerHost.NestedController>();

        //Assert
        await Assert.That(controller).IsNotNull();
    }
}
