using System.Threading;
using System.Threading.Tasks;
using NSubstitute;
using Xunit;

namespace ReferenceExamples;

public sealed class MyServiceTests
{
    private readonly IMyDependency _myDependency;
    private readonly IMyRepository _myRepository;
    private readonly IMyService _sut;
    private readonly MyModel _model;
    private readonly MyModel _preparedModel;

    public MyServiceTests()
    {
        _myDependency = Substitute.For<IMyDependency>();
        _myRepository = Substitute.For<IMyRepository>();
        _model = new MyModel("input");
        _preparedModel = new MyModel("prepared");
        _myDependency.Prepare(_model).Returns(_preparedModel);
        _sut = new MyService(_myDependency, _myRepository);
    }

    [Fact]
    public async Task UpdateAsync_ReturnsRepositoryResult_When_RepositoryCompletes()
    {
        // Arrange
        var expectedResult = new MyResult("repository-result");
        _myRepository.UpdateAsync(_preparedModel, CancellationToken.None).Returns(Task.FromResult(expectedResult));

        // Act
        var result = await _sut.UpdateAsync(_model, CancellationToken.None).ConfigureAwait(false);

        // Assert
        Assert.Same(expectedResult, result);
    }
}
