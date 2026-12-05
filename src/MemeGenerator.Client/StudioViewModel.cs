using System.Globalization;
using Microsoft.AspNetCore.Components.Forms;

namespace MemeGenerator.Client;

/// <summary>Owns the catalogue, template editor and composition presentation state.</summary>
internal sealed class StudioViewModel : IDisposable, IStudioCanvasEvents
{
    private readonly IStudioService _service;
    private readonly CancellationTokenSource _lifetime = new();
    private ClientTemplateModel[] _models = Array.Empty<ClientTemplateModel>();
    private Guid _id;
    private UploadModel? _upload;

    public event Action? Changed;

    public TemplateAdapter[] Templates { get; private set; } = Array.Empty<TemplateAdapter>();

    public ZoneAdapter[] Zones { get; private set; } = Array.Empty<ZoneAdapter>();

    public string Search { get; set; } = "";

    public string Name { get; set; } = "";

    public string ImageUrl { get; private set; } = "";

    /// <summary>Gets the original name of the last successfully imported image.</summary>
    public string SelectedFileName { get; private set; } = "";

    public string Language { get; private set; } = "en";

    public string Theme { get; private set; } = "light";

    public string? Error { get; private set; }

    public string? Reference { get; private set; }

    public string? Success { get; private set; }

    public string Mode { get; private set; } = "catalogue";

    public bool ImpactAvailable { get; private set; }

    public bool Busy { get; private set; }

    public bool ConfirmDelete { get; set; }

    public int Selected { get; set; }

    public int Page { get; private set; } = 1;

    public int Total { get; private set; }

    public bool Existing => _id != Guid.Empty;

    public bool NeedsRender { get; private set; }

    /// <summary>Creates the studio presentation state.</summary>
    /// <param name="service">Frontend actions.</param>
    public StudioViewModel(IStudioService service) { _service = service; }

    /// <summary>Loads preferences and the initial catalogue.</summary>
    /// <returns>Initialization completion.</returns>
    public async Task InitializeAsync()
    {
        await ExecuteAsync(async () =>
        {
            var preferences = await _service.InitializeAsync().ConfigureAwait(true);
            Language = preferences[0]; Theme = preferences[1]; ImpactAvailable = preferences[2] == "true";
            ApplyCulture();
            await LoadAsync().ConfigureAwait(true);
        }).ConfigureAwait(true);
    }

    /// <summary>Changes the current language and persists it.</summary>
    /// <param name="language">Requested supported language.</param>
    /// <returns>Preference completion.</returns>
    public async Task LanguageAsync(string language)
    {
        Language = language == "fr" ? "fr" : "en";
        ApplyCulture();
        await _service.SetPreferenceAsync("language", Language).ConfigureAwait(true);
    }

    /// <summary>Sets the culture used by localized resources.</summary>
    private void ApplyCulture()
    {
        var culture = CultureInfo.GetCultureInfo(Language);
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
    }

    /// <summary>Toggles the persisted color theme.</summary>
    /// <returns>Preference completion.</returns>
    public async Task ThemeAsync()
    {
        Theme = Theme == "dark" ? "light" : "dark";
        await _service.SetPreferenceAsync("theme", Theme).ConfigureAwait(true);
    }

    /// <summary>Loads a catalogue page through the frontend service.</summary>
    /// <param name="page">Requested page.</param>
    /// <returns>Load completion.</returns>
    public async Task BrowseAsync(int page = 1)
    {
        Page = page;
        await ExecuteAsync(LoadAsync).ConfigureAwait(true);
    }

    /// <summary>Loads the current query and updates presentation cards.</summary>
    /// <returns>Load completion.</returns>
    private async Task LoadAsync()
    {
        var result = await _service.ListAsync(Search, Page, _lifetime.Token).ConfigureAwait(true);
        _models = result.Items;
        Templates = _models.Select(PresentationMapper.ToAdapterFromModel).ToArray();
        Total = result.Total;
    }

    /// <summary>Opens a saved model in the composer or editor.</summary>
    /// <param name="id">Template identity.</param>
    /// <param name="editing">Whether to edit the definition.</param>
    public void Open(Guid id, bool editing)
    {
        var model = _models.Single(m => m.Id == id);
        _id = id; Name = model.Name; ImageUrl = model.ImageUrl; _upload = null; SelectedFileName = "";
        Zones = model.Zones.Select(PresentationMapper.ToAdapterFromModel).ToArray();
        Selected = 0; Mode = editing ? "editor" : "composer"; Error = null; Success = null; ConfirmDelete = false; NeedsRender = true;
    }

    /// <summary>Starts a new template definition.</summary>
    public void Create()
    {
        _id = Guid.Empty; Name = ""; ImageUrl = ""; _upload = null; SelectedFileName = ""; Zones = Array.Empty<ZoneAdapter>();
        Mode = "editor"; Error = null; Success = null; ConfirmDelete = false;
    }

    /// <summary>Returns to the catalogue after explicit navigation.</summary>
    public void Back() { Mode = "catalogue"; Error = null; Success = null; ConfirmDelete = false; }

    /// <summary>Reads a new image and resets zones for its new coordinate system.</summary>
    /// <param name="file">Selected browser file.</param>
    /// <returns>Image selection completion.</returns>
    public async Task UploadAsync(IBrowserFile file)
    {
        await ExecuteAsync(async () =>
        {
            _upload = await _service.ReadImageAsync(file, _lifetime.Token).ConfigureAwait(true);
            ImageUrl = _upload.PreviewUrl;
            SelectedFileName = file.Name;
            Zones = new[] { new ZoneAdapter { Label = Language == "fr" ? "Texte 1" : "Caption 1", X = 0.05, Y = 0.05, Width = 0.9, Height = 0.25 } };
            Selected = 0; NeedsRender = true;
        }).ConfigureAwait(true);
    }

    /// <summary>Adds a text zone to the definition.</summary>
    public void AddZone()
    {
        if (Zones.Length >= 12) return;
        Zones = Zones.Append(new ZoneAdapter { Label = $"{(Language == "fr" ? "Texte" : "Caption")} {Zones.Length + 1}", X = 0.05, Y = 0.7, Width = 0.9, Height = 0.25 }).ToArray();
        Selected = Zones.Length - 1; NeedsRender = true;
    }

    /// <summary>Removes the selected text zone.</summary>
    public void RemoveZone() { Zones = Zones.Where((_, i) => i != Selected).ToArray(); Selected = Math.Max(0, Selected - 1); NeedsRender = true; }

    /// <summary>Requests a refreshed canvas after a presentation change.</summary>
    public void Refresh()
    {
        NeedsRender = true;
    }

    /// <summary>Renders the current state after the canvas element exists.</summary>
    /// <returns>Render completion.</returns>
    public async Task RenderAsync()
    {
        NeedsRender = false;
        if (ImageUrl.Length == 0) return;
        try { await _service.RenderAsync(ImageUrl, Zones, Mode == "editor", Selected, this).ConfigureAwait(true); }
        catch (ClientOperationException exception) { Error = exception.Code; Changed?.Invoke(); }
    }

    /// <summary>Receives a completed pointer operation from the canvas editor.</summary>
    /// <param name="index">Zone index.</param>
    /// <param name="x">Normalized left position.</param>
    /// <param name="y">Normalized top position.</param>
    /// <param name="width">Normalized width.</param>
    /// <param name="height">Normalized height.</param>
    public void SetZone(int index, double x, double y, double width, double height)
    {
        if (_lifetime.IsCancellationRequested || index < 0 || index >= Zones.Length) return;
        var zone = Zones[index]; zone.X = x; zone.Y = y; zone.Width = width; zone.Height = height;
        Selected = index; Changed?.Invoke();
    }

    /// <summary>Saves the editor state through the frontend action service.</summary>
    /// <returns>Save completion.</returns>
    public async Task SaveAsync()
    {
        await ExecuteAsync(async () =>
        {
            var result = await _service.SaveAsync(new(_id, Name, ImageUrl, 0, 0, Zones.Select(PresentationMapper.ToModelFromAdapter).ToArray()), _upload, _lifetime.Token).ConfigureAwait(true);
            _id = result.Id; ImageUrl = result.ImageUrl; _upload = null; Mode = "composer"; Success = "saved"; NeedsRender = true;
            await LoadAsync().ConfigureAwait(true);
        }).ConfigureAwait(true);
    }

    /// <summary>Deletes after the view has collected confirmation.</summary>
    /// <returns>Deletion completion.</returns>
    public async Task DeleteAsync()
    {
        if (!ConfirmDelete) return;
        await ExecuteAsync(async () =>
        {
            await _service.DeleteAsync(_id, _lifetime.Token).ConfigureAwait(true);
            Mode = "catalogue"; ConfirmDelete = false; Success = "deleted";
            await LoadAsync().ConfigureAwait(true);
        }).ConfigureAwait(true);
    }

    /// <summary>Copies or downloads the browser-generated PNG.</summary>
    /// <param name="copy">Whether to use clipboard instead of download.</param>
    /// <returns>Export completion.</returns>
    public async Task ExportAsync(bool copy)
    {
        await ExecuteAsync(async () =>
        {
            if (!await _service.ExportAsync(copy).ConfigureAwait(true)) throw new ClientOperationException("clipboard");
            Success = copy ? "copied" : "downloaded";
        }).ConfigureAwait(true);
    }

    /// <summary>Tracks action state and retains editable input on failure.</summary>
    /// <param name="action">The awaited action.</param>
    /// <returns>Action completion.</returns>
    private async Task ExecuteAsync(Func<Task> action)
    {
        if (Busy) return;
        Busy = true; Error = null; Reference = null; Success = null;
        try { await action().ConfigureAwait(true); }
        catch (ClientOperationException exception) { Error = exception.Code; Reference = exception.Reference; }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested) { }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException) { Error = "connection"; }
        finally { Busy = false; }
    }

    /// <inheritdoc />
    public void Dispose() { _lifetime.Cancel(); _lifetime.Dispose(); }
}
