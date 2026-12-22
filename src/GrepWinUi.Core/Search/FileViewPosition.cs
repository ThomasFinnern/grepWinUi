namespace GrepWinUi.Core.Search;

/// <summary>Position of the file view: which file of the result and which hit of the file is the current one.</summary>
/// <param name="File">Index of the file in the result.</param>
/// <param name="FileCount">Number of files in the result.</param>
/// <param name="Hit">Index of the current hit (0 also without hits).</param>
/// <param name="HitCount">Number of hits in the file (0 while it is loaded).</param>
public sealed record FileViewPosition(int File, int FileCount, int Hit = 0, int HitCount = 0)
{
    /// <summary>True when there is a hit before the current one.</summary>
    public bool HasPreviousHit => Hit > 0;

    /// <summary>True when there is a hit after the current one.</summary>
    public bool HasNextHit => Hit + 1 < HitCount;

    /// <summary>True when there is a file before the current one.</summary>
    public bool HasPreviousFile => File > 0;

    /// <summary>True when there is a file after the current one.</summary>
    public bool HasNextFile => File + 1 < FileCount;

    /// <summary>True when <see cref="StepHit"/> can go back: to another hit or file.</summary>
    public bool CanStepBack => HasPreviousHit || HasPreviousFile;

    /// <summary>True when <see cref="StepHit"/> can go on: to another hit or file.</summary>
    public bool CanStepOn => HasNextHit || HasNextFile;

    /// <summary>
    /// Next (1) or previous (-1) hit; at the end of the file the first hit of the next file, at its start the last hit
    /// of the previous file (<see cref="WithHits"/> finds it once the file is loaded). Stays at the ends of the result.
    /// </summary>
    public FileViewPosition StepHit(int step) =>
        (step > 0 ? HasNextHit : HasPreviousHit) ? MoveHit(step)
        : step > 0 && HasNextFile ? MoveFile(1)
        : step < 0 && HasPreviousFile ? MoveFile(-1) with { Hit = int.MaxValue }
        : this;

    /// <summary>Position once the number of hits of the file is known.</summary>
    public FileViewPosition WithHits(int count) => this with { Hit = Math.Clamp(Hit, 0, Math.Max(0, count - 1)), HitCount = count };

    /// <summary>Other hit of the same file, <paramref name="step"/> away; stays inside the hits.</summary>
    public FileViewPosition MoveHit(int step) => this with { Hit = Math.Clamp(Hit + step, 0, Math.Max(0, HitCount - 1)) };

    /// <summary>Other file, <paramref name="step"/> away (inside the files), at its first hit; hits unknown until loaded.</summary>
    public FileViewPosition MoveFile(int step) => new(Math.Clamp(File + step, 0, Math.Max(0, FileCount - 1)), FileCount);

    /// <summary>E.g. "Hit 3 / 12     File 2 / 48" ("No hits" without hits).</summary>
    public string Text => (HitCount > 0 ? $"Hit {Hit + 1} / {HitCount}" : "No hits") + $"     File {File + 1} / {FileCount}";
}
