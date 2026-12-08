namespace Chd.Gallery.Api.Models;

public record MediaItem(string Name, string Kind, string Place);

public record GalleryView(List<MediaItem> Items, List<MediaItem> Copies, List<MediaItem> Disk);

public record UploadOutcome(List<MediaItem> Items, List<string> Errors);

public class UploadRequest
{
    public List<IFormFile> Files { get; set; } = [];
    public string Destination { get; set; } = "image";
    public string? Format { get; set; }
    public uint? Width { get; set; }
    public uint? Height { get; set; }
    public int? Percentage { get; set; }
    public int? MaxKb { get; set; }
    public int? Density { get; set; }
    public uint? Depth { get; set; }
    public bool? IgnoreAspect { get; set; }
    public string? Prefix { get; set; }
}
