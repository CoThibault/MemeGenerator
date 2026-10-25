using MemeGenerator.Core;
using Xunit;

namespace MemeGenerator.UnitTests;

public sealed class TemplateValidatorTests
{
    private readonly TemplateValidator _sut;
    private readonly ZoneModel _zone;

    public TemplateValidatorTests()
    {
        _sut = new TemplateValidator();
        _zone = new ZoneModel("Caption", 0.1, 0.1, 0.8, 0.3);
    }

    [Fact]
    public void Validate_ReturnsNoError_When_DefinitionIsValid()
    {
        // Arrange
        var input = new TemplateInputModel("Harold", new[] { _zone });
        // Act
        var result = _sut.Validate(input);
        // Assert
        Assert.Null(result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Validate_ReturnsNameError_When_NameIsBlank(string name)
    {
        // Arrange
        var input = new TemplateInputModel(name, new[] { _zone });
        // Act
        var result = _sut.Validate(input);
        // Assert
        Assert.Equal("invalid_name", result);
    }

    [Theory]
    [InlineData(double.NaN, 0.2)]
    [InlineData(double.PositiveInfinity, 0.2)]
    [InlineData(-0.1, 0.2)]
    [InlineData(0.9, 0.2)]
    [InlineData(0.1, 0.001)]
    public void Validate_ReturnsZoneError_When_RectangleIsInvalid(double x, double width)
    {
        // Arrange
        var input = new TemplateInputModel("Harold", new[] { _zone with { X = x, Width = width } });
        // Act
        var result = _sut.Validate(input);
        // Assert
        Assert.Equal("invalid_zones", result);
    }

    [Fact]
    public void Validate_ReturnsZoneError_When_NoZonesExist()
    {
        // Arrange
        var input = new TemplateInputModel("Harold", Array.Empty<ZoneModel>());
        // Act
        var result = _sut.Validate(input);
        // Assert
        Assert.Equal("invalid_zones", result);
    }
}
