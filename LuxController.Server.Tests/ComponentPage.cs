// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.RenderTree;
using Microsoft.Extensions.Logging.Abstractions;
using System.Runtime.ExceptionServices;

namespace LuxController.Server.Tests;

/// <summary>
/// A page with one component, as a circuit draws it. Its browser never tells that it drew a change, so the events of
/// the elements of before still arrive, as those a browser sent before it knew
/// </summary>
/// <param name="services">The services of the circuit</param>
internal sealed class ComponentPage(IServiceProvider services) : Renderer(services, NullLoggerFactory.Instance)
{
    #region Fields

    /// <summary>
    /// The browser drew the last change, which never happens
    /// </summary>
    private readonly TaskCompletionSource _drawn = new TaskCompletionSource();

    /// <summary>
    /// The component; <see langword="null"/> before the first drawing
    /// </summary>
    private int? _root;

    #endregion

    #region Public methods

    /// <summary>
    /// Draws the component, the same one each time
    /// </summary>
    /// <typeparam name="T">The component</typeparam>
    /// <param name="parameters">Its parameters</param>
    public Task DrawAsync<T>(Dictionary<string, object?> parameters) where T : IComponent =>
        this.Dispatcher.InvokeAsync(() =>
        {
            this._root ??= this.AssignRootComponentId(this.InstantiateComponent(typeof(T)));
            _ = this.RenderRootComponentAsync(this._root.Value, ParameterView.FromDictionary(parameters));
        });

    /// <summary>
    /// The first value of an attribute on the page
    /// </summary>
    /// <param name="attribute">The name of the attribute</param>
    /// <returns>The value; <see langword="null"/> without the attribute</returns>
    public Task<string?> ReadAsync(string attribute) =>
        this.Dispatcher.InvokeAsync(() =>
            this.Frames(attribute).Select(frame => frame.AttributeValue?.ToString()).FirstOrDefault());

    /// <summary>
    /// What raises an event of the first element that takes it now, whatever the page draws meanwhile
    /// </summary>
    /// <param name="attribute">The attribute of the event, as <c>onchange</c></param>
    /// <returns>Raises the event with its arguments</returns>
    public async Task<Func<EventArgs, Task>> EventAsync(string attribute)
    {
        ulong handler = await this.Dispatcher.InvokeAsync(() => this.Frames(attribute).First().AttributeEventHandlerId);

        return arguments => this.Dispatcher.InvokeAsync(() => this.DispatchEventAsync(handler, null, arguments));
    }

    #endregion

    #region Protected methods

    /// <inheritdoc/>
    protected override Task UpdateDisplayAsync(in RenderBatch renderBatch) => this._drawn.Task;

    /// <inheritdoc/>
    protected override void HandleException(Exception exception) => ExceptionDispatchInfo.Throw(exception);

    #endregion

    #region Private methods

    /// <summary>
    /// The attributes of a name on the elements of the page, in their order
    /// </summary>
    /// <param name="attribute">The name</param>
    /// <returns>The attributes</returns>
    private List<RenderTreeFrame> Frames(string attribute)
    {
        List<RenderTreeFrame> found = new List<RenderTreeFrame>();

        void Search(int component)
        {
            ArrayRange<RenderTreeFrame> frames = this.GetCurrentRenderTreeFrames(component);
            bool element = false;

            for (int index = 0; index < frames.Count; index++)
            {
                RenderTreeFrame frame = frames.Array[index];
                if (frame.FrameType == RenderTreeFrameType.Component)
                    Search(frame.ComponentId);
                if (frame.FrameType != RenderTreeFrameType.Attribute)
                    element = frame.FrameType == RenderTreeFrameType.Element;
                else if (element && frame.AttributeName == attribute)
                    found.Add(frame);
            }
        }

        Search(this._root!.Value);
        return found;
    }

    #endregion

    #region Properties

    /// <inheritdoc/>
    public override Dispatcher Dispatcher { get; } = Dispatcher.CreateDefault();

    #endregion
}
