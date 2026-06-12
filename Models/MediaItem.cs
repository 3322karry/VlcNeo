namespace VlcNeo.Models;

public class MediaItem
{
    public string FilePath { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public TimeSpan Duration { get; set; }
    public bool IsSelected { get; set; }

    public string DisplayTitle => !string.IsNullOrEmpty(Title) ? Title : System.IO.Path.GetFileNameWithoutExtension(FilePath);
    public string DurationText => Duration.TotalHours >= 1
        ? Duration.ToString(@"h\:mm\:ss")
        : Duration.ToString(@"m\:ss");
}
