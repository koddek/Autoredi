namespace Autoredi.Tests.Registration;

/// <summary>
/// The central registration contract: fill gaps, never replace, never duplicate.
/// </summary>
public class RegistrationContractTests
{
    [Test]
    public async Task When_ManualInstanceExists_Should_NotReplaceIt()
    {
        //Arrange
        var manual = new TestSettings();
        var services = new ServiceCollection();
        services.AddSingleton(manual);

        //Act
        services.AddAutorediServices();
        using var provider = services.BuildServiceProvider();
        var resolved = provider.GetRequiredService<TestSettings>();

        //Assert
        await Assert.That(ReferenceEquals(resolved, manual)).IsTrue();
    }

    [Test]
    public async Task When_ManualFactoryExists_Should_NotReplaceIt()
    {
        //Arrange
        var manual = new TestLogService();
        var services = new ServiceCollection();
        services.AddSingleton<ITestLogService>(_ => manual);

        //Act
        services.AddAutorediServices();
        using var provider = services.BuildServiceProvider();
        var resolved = provider.GetRequiredService<ITestLogService>();

        //Assert
        await Assert.That(ReferenceEquals(resolved, manual)).IsTrue();
    }

    [Test]
    public async Task When_ManualTypeRegistrationNamesAnotherImplementation_Should_KeepBoth()
    {
        //Arrange
        var services = new ServiceCollection();
        services.AddTransient<ITestLogService, ManualLogService>();

        //Act
        services.AddAutorediServices();
        using var provider = services.BuildServiceProvider();
        var resolved = provider.GetServices<ITestLogService>().Select(service => service.GetType()).ToList();

        //Assert
        await Assert.That(resolved.OrderBy(type => type.Name))
            .IsEquivalentTo(new[] { typeof(ManualLogService), typeof(TestLogService) });
    }

    [Test]
    public async Task When_ManualKeyedInstanceExists_Should_NotReplaceIt()
    {
        //Arrange
        var manual = new TestSmsSender();
        var services = new ServiceCollection();
        services.AddKeyedSingleton<ITestMessageSender>(ServiceKeys.Email, manual);

        //Act
        services.AddAutorediServices();
        using var provider = services.BuildServiceProvider();
        var resolved = provider.GetRequiredKeyedService<ITestMessageSender>(ServiceKeys.Email);

        //Assert
        await Assert.That(ReferenceEquals(resolved, manual)).IsTrue();
    }

    [Test]
    public async Task When_GeneratedMethodRunsTwice_Should_AddNoDuplicates()
    {
        //Arrange
        var once = new ServiceCollection();
        once.AddAutorediServices();
        var twice = new ServiceCollection();
        twice.AddAutorediServices();
        twice.AddAutorediServices();

        //Act
        var onceCount = once.Count;
        var twiceCount = twice.Count;

        //Assert
        await Assert.That(twiceCount).IsEqualTo(onceCount);
    }

    [Test]
    public async Task When_GeneratedMethodRuns_Should_ReturnTheSameCollection()
    {
        //Arrange
        var services = new ServiceCollection();

        //Act
        var result = services.AddAutorediServices();

        //Assert
        await Assert.That(ReferenceEquals(services, result)).IsTrue();
    }
}
