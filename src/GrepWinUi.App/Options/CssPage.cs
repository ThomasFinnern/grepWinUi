using GrepWinUi.Core.AppData.Config;
using GrepWinUi.Core.Search;
using SaveAndLoad;

namespace GrepWinUi.App.Options;

/// <summary>
/// Settings page with a text editor (fixed font) for the style sheet of one result pane
/// (<see cref="ResultCss"/>). Save writes the user's copy (only when the text was changed);
/// "Reset to standard" puts the standard text into the editor.
/// </summary>
internal sealed class CssPage : OptionsPage
{
    private readonly StorageFolders _folders;
    private readonly string _fileName;
    private readonly string _title;
    private readonly Label _source = new() { AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(0, 0, 0, 6) };
    private readonly TextBox _editor = new()
    {
        Multiline = true,
        AcceptsReturn = true,
        AcceptsTab = true,
        WordWrap = false,
        ScrollBars = ScrollBars.Both,
        Dock = DockStyle.Fill,
        Font = new Font(FontFamily.GenericMonospace, 9.75f),
    };
    private string _loadedText = "";

    /// <summary>Creates the page for the style sheet <paramref name="fileName"/>.</summary>
    /// <param name="title">Page title, e.g. "File list CSS".</param>
    /// <param name="fileName"><see cref="ResultCss.FileListFileName"/> or <see cref="ResultCss.MatchingLinesFileName"/>.</param>
    /// <param name="folders">User and defaults folder of the style sheets.</param>
    public CssPage(string title, string fileName, StorageFolders folders)
    {
        _title = title;
        _fileName = fileName;
        _folders = folders;

        Button reset = new() { Text = "Reset to standard", AutoSize = true };
        reset.Click += (_, _) => _editor.Text = ResultCss.Standard(_folders, _fileName).ReplaceLineEndings("\r\n");
        Button classes = new() { Text = "Classes and standard values...", AutoSize = true };
        classes.Click += (_, _) => ShowClassInfo();
        FlowLayoutPanel bottom = new() { Dock = DockStyle.Bottom, AutoSize = true, FlowDirection = FlowDirection.RightToLeft };
        bottom.Controls.AddRange([reset, classes]);

        Controls.Add(_editor);
        Controls.Add(_source);
        Controls.Add(bottom);

        CssText css = ResultCss.Load(_folders, _fileName);
        _source.Text = (css.Source == LoadSource.UserFile
                ? $"Your copy: {Path.Combine(_folders.UserFolder, _fileName)}"
                : $"Standard (Save writes your copy to {Path.Combine(_folders.UserFolder, _fileName)})")
            + (css.Problem is null ? "" : $"\n{css.Problem}");
        _loadedText = css.Text.ReplaceLineEndings("\r\n");
        _editor.Text = _loadedText;
    }

    /// <inheritdoc/>
    public override string Title => _title;

    /// <summary>Fixed info: the selectors the pane uses, what they mark and their standard values.</summary>
    private void ShowClassInfo()
    {
        using TextInfoForm info = new($"{_title}: classes and standard values",
            ResultCssInfo.Text(_fileName, ResultCss.Standard(_folders, _fileName)));
        info.ShowDialog(this);
    }

    /// <inheritdoc/>
    public override void LoadFrom(AppConfig config)
    {
        // The style sheet is a file of its own, not part of the settings.
    }

    /// <inheritdoc/>
    public override void SaveTo(AppConfig config)
    {
        // The style sheet is saved in SaveFiles.
    }

    /// <inheritdoc/>
    public override string? SaveFiles()
    {
        if (_editor.Text == _loadedText)
        {
            return null;
        }
        try
        {
            ResultCss.SaveUser(_folders, _fileName, _editor.Text);
            _loadedText = _editor.Text;
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return $"{_title} not saved: {ex.Message}";
        }
    }
}
