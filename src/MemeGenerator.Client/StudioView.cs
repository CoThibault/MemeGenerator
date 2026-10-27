using Microsoft.AspNetCore.Components;

namespace MemeGenerator.Client;

/// <summary>Forwards workspace interactions to the studio shell that owns shared rendering.</summary>
public abstract class StudioView : ComponentBase
{
    /// <summary>Gets or sets the shell callback that coordinates an interaction.</summary>
    [Parameter]
    public EventCallback<Func<Task>> OnAction { get; set; }

    /// <summary>Runs an asynchronous workspace action through the shell.</summary>
    /// <param name="action">Workspace action.</param>
    /// <returns>Interaction completion.</returns>
    protected async Task RunAsync(Func<Task> action)
    {
        await OnAction.InvokeAsync(action).ConfigureAwait(true);
    }

    /// <summary>Runs a synchronous workspace action through the shell.</summary>
    /// <param name="action">Workspace action.</param>
    /// <returns>Shell notification completion.</returns>
    protected async Task RunAsync(Action action)
    {
        await OnAction.InvokeAsync(() =>
        {
            action();
            return Task.CompletedTask;
        }).ConfigureAwait(true);
    }
}
