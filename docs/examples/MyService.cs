using System;
using System.Threading;
using System.Threading.Tasks;

namespace ReferenceExamples;

/// <summary>
/// Represents valid internal data supplied to an update operation.
/// </summary>
/// <param name="Value">The value to prepare and persist.</param>
internal sealed record MyModel(string Value);

/// <summary>
/// Represents the confirmed result of a repository update.
/// </summary>
/// <param name="Value">The value describing the confirmed result.</param>
internal sealed record MyResult(string Value);

/// <summary>
/// Prepares already valid internal data without performing asynchronous work.
/// </summary>
internal interface IMyDependency
{
    /// <summary>
    /// Prepares the model for persistence.
    /// </summary>
    /// <param name="model">The valid model supplied by the caller.</param>
    /// <returns>The prepared model.</returns>
    MyModel Prepare(MyModel model);
}

/// <summary>
/// Persists prepared data using an asynchronous storage operation.
/// </summary>
internal interface IMyRepository
{
    /// <summary>
    /// Updates storage with already prepared, valid data.
    /// </summary>
    /// <param name="model">The prepared model to persist.</param>
    /// <param name="cancellationToken">The token used to request cancellation.</param>
    /// <returns>The confirmed repository result.</returns>
    /// <exception cref="OperationCanceledException">Cancellation is observed before a confirmed result is returned.</exception>
    Task<MyResult> UpdateAsync(MyModel model, CancellationToken cancellationToken);
}

/// <summary>
/// Coordinates preparation and persistence of already valid update inputs.
/// </summary>
internal interface IMyService
{
    /// <summary>
    /// Prepares the supplied model and returns the confirmed repository result.
    /// </summary>
    /// <param name="model">The valid model supplied by the caller.</param>
    /// <param name="cancellationToken">The token used to request cancellation.</param>
    /// <returns>The exact result returned by the repository.</returns>
    /// <exception cref="OperationCanceledException">Cancellation is observed before a confirmed result is returned.</exception>
    Task<MyResult> UpdateAsync(MyModel model, CancellationToken cancellationToken);
}

/// <inheritdoc />
internal sealed class MyService : IMyService
{
    private readonly IMyDependency _myDependency;
    private readonly IMyRepository _myRepository;

    /// <summary>
    /// Creates a service with its preparation and persistence dependencies.
    /// </summary>
    /// <param name="myDependency">The component that prepares valid models.</param>
    /// <param name="myRepository">The component that persists prepared models.</param>
    public MyService(IMyDependency myDependency, IMyRepository myRepository)
    {
        _myDependency = myDependency;
        _myRepository = myRepository;
    }

    /// <inheritdoc />
    public async Task<MyResult> UpdateAsync(MyModel model, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var preparedModel = _myDependency.Prepare(model);
        cancellationToken.ThrowIfCancellationRequested();
        var result = await _myRepository.UpdateAsync(preparedModel, cancellationToken).ConfigureAwait(false);
        return result;
    }
}
