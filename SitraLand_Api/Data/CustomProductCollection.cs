namespace SitraLand_Api.Data;
public class CustomProductCollection
{
 public int CollectionId { get; set; }
 public string Title { get; set; } = string.Empty;
 public string? Subtitle { get; set; }
 public bool IsActive { get; set; } = true;
 public int SortOrder { get; set; }
 public string DisplayMode { get; set; } = "carousel";
 public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
 public ICollection<CustomProductCollectionItem> Items { get; set; } = new List<CustomProductCollectionItem>();
}