namespace SitraLand_Api.Data;
public class CustomProductCollectionItem
{
 public int CollectionId { get; set; }
 public CustomProductCollection Collection { get; set; } = null!;
 public int ProductId { get; set; }
 public Product Product { get; set; } = null!;
 public int SortOrder { get; set; }
}