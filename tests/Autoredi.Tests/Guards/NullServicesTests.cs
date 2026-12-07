namespace Autoredi.Tests.Guards;

/// <summary>
/// The null-collection guard every generated method carries.
/// </summary>
public class NullServicesTests
{
    [Test]
    public async Task When_DefaultMethodGetsNull_Should_ThrowArgumentNullException()
    {
        //Arrange
        IServiceCollection? services = null;

        //Act
        var exception = Assert.Throws<ArgumentNullException>(() => services!.AddAutorediServices());

        //Assert
        await Assert.That(exception.ParamName).IsEqualTo("services");
    }

    [Test]
    public async Task When_AllMethodGetsNull_Should_ThrowArgumentNullException()
    {
        //Arrange
        IServiceCollection? services = null;

        //Act
        var exception = Assert.Throws<ArgumentNullException>(() => services!.AddAutorediServicesAll());

        //Assert
        await Assert.That(exception.ParamName).IsEqualTo("services");
    }
}
