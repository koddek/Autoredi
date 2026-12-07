using Samples.Common.Interfaces;
using Samples.Modular.Infrastructure.Services;

namespace Autoredi.Tests.Groups;

/// <summary>
/// Group partitioning, assembly-wide registration, cross-assembly aggregation, and priority.
/// </summary>
public class GroupRegistrationTests
{
    [Test]
    public async Task When_FirebaseGroupRuns_Should_RegisterOnlyFirebaseServices()
    {
        //Arrange
        var services = new ServiceCollection();

        //Act
        services.AddAutorediServicesFirebase();
        using var provider = services.BuildServiceProvider();

        //Assert
        await Assert.That(provider.GetService<FirebaseConfig>()).IsNotNull();
        await Assert.That(provider.GetService<FirebaseRepo>()).IsNotNull();
        await Assert.That(provider.GetService<FirebaseLogger>()).IsNotNull();
        await Assert.That(provider.GetService<AccountService>()).IsNull();
        await Assert.That(provider.GetService<DefaultService>()).IsNull();
    }

    [Test]
    public async Task When_AccountGroupRuns_Should_RegisterOnlyAccountServices()
    {
        //Arrange
        var services = new ServiceCollection();

        //Act
        services.AddAutorediServicesAccount();
        using var provider = services.BuildServiceProvider();

        //Assert
        await Assert.That(provider.GetService<AccountService>()).IsNotNull();
        await Assert.That(provider.GetService<FirebaseConfig>()).IsNull();
        await Assert.That(provider.GetService<DefaultService>()).IsNull();
    }

    [Test]
    public async Task When_DefaultMethodRuns_Should_ExcludeGroupedServices()
    {
        //Arrange
        var services = new ServiceCollection();

        //Act
        services.AddAutorediServices();
        using var provider = services.BuildServiceProvider();

        //Assert
        await Assert.That(provider.GetService<DefaultService>()).IsNotNull();
        await Assert.That(provider.GetService<FirebaseConfig>()).IsNull();
        await Assert.That(provider.GetService<AccountService>()).IsNull();
        await Assert.That(provider.GetService<AlphaService>()).IsNull();
    }

    [Test]
    public async Task When_AssemblyMethodRuns_Should_IncludeEveryGroup()
    {
        //Arrange
        var services = new ServiceCollection();

        //Act
        services.AddAutorediServicesAutorediTests();
        using var provider = services.BuildServiceProvider();

        //Assert
        await Assert.That(provider.GetService<FirebaseConfig>()).IsNotNull();
        await Assert.That(provider.GetService<AccountService>()).IsNotNull();
        await Assert.That(provider.GetService<DefaultService>()).IsNotNull();
        await Assert.That(provider.GetService<AlphaService>()).IsNotNull();
    }

    [Test]
    public async Task When_AllMethodRuns_Should_IncludeReferencedAssemblies()
    {
        //Arrange
        var services = new ServiceCollection();

        //Act
        services.AddAutorediServicesAll();
        using var provider = services.BuildServiceProvider();

        //Assert
        await Assert.That(provider.GetService<DefaultService>()).IsNotNull();
        await Assert.That(provider.GetService<FirebaseCore>()).IsNotNull();
        await Assert.That(provider.GetService<DatabaseService>()).IsNotNull();
    }

    [Test]
    public async Task When_AllMethodRuns_Should_KeepBothImplementationsOfSharedContract()
    {
        //Arrange
        var services = new ServiceCollection();

        //Act
        services.AddAutorediServicesAll();
        services.AddAutorediServicesAll();
        using var provider = services.BuildServiceProvider();
        var channels = provider.GetServices<IAuditChannel>().Select(channel => channel.Name).ToList();

        //Assert
        await Assert.That(channels.OrderBy(name => name, StringComparer.Ordinal))
            .IsEquivalentTo(new[] { "database", "file" });
    }

    [Test]
    public async Task When_ReferencedAssemblyGroupRuns_Should_RegisterOnlyThatGroup()
    {
        //Arrange
        var services = new ServiceCollection();
        services.AddAutorediServices();

        //Act
        global::Samples.Modular.Infrastructure.Autoredi.AutorediServiceCollectionExtensions
            .AddAutorediServicesStorage(services);
        using var provider = services.BuildServiceProvider();

        //Assert
        await Assert.That(provider.GetService<DatabaseService>()).IsNotNull();
        await Assert.That(provider.GetService<FirebaseCore>()).IsNull();
        await Assert.That(provider.GetService<DefaultService>()).IsNotNull();
    }

    [Test]
    public async Task When_PrioritiesDiffer_Should_RegisterHighestPriorityLast()
    {
        //Arrange
        var services = new ServiceCollection();

        //Act
        services.AddAutorediServicesFirebase();
        var descriptors = services.Select(descriptor => descriptor.ServiceType).ToList();

        //Assert
        var logger = descriptors.IndexOf(typeof(FirebaseLogger));  // priority 0
        var repo = descriptors.IndexOf(typeof(FirebaseRepo));      // priority 10
        var config = descriptors.IndexOf(typeof(FirebaseConfig));  // priority 100
        await Assert.That(logger).IsGreaterThanOrEqualTo(0);
        await Assert.That(logger).IsLessThan(repo);
        await Assert.That(repo).IsLessThan(config);
    }

    [Test]
    public async Task When_PrioritiesTie_Should_OrderByTypeName()
    {
        //Arrange
        var services = new ServiceCollection();

        //Act
        services.AddAutorediServicesPriorityTie();
        var descriptors = services.Select(descriptor => descriptor.ServiceType).ToList();

        //Assert
        var alpha = descriptors.IndexOf(typeof(AlphaService));
        var beta = descriptors.IndexOf(typeof(BetaService));
        var gamma = descriptors.IndexOf(typeof(GammaService));
        await Assert.That(alpha).IsGreaterThanOrEqualTo(0);
        await Assert.That(alpha).IsLessThan(beta);
        await Assert.That(beta).IsLessThan(gamma);
    }
}
