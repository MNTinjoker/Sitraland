using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SitraLand_Api.Migrations
{
    public partial class AddBasketItems : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BasketItems",
                columns: table => new
                {
                    BasketItemId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BasketId = table.Column<int>(type: "int", nullable: false),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    ProductName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    UnitPrice = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BasketItems", x => x.BasketItemId);
                    table.ForeignKey("FK_BasketItems_Baskets_BasketId", x => x.BasketId, "Baskets", "BasketId", onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex("IX_BasketItems_BasketId_ProductId", "BasketItems", new[] { "BasketId", "ProductId" }, unique: true);

            // Existing orders only stored product IDs and quantities. Per-line historical
            // prices were not retained, so UnitPrice intentionally remains NULL.
            migrationBuilder.Sql(@"
INSERT INTO [BasketItems] ([BasketId], [ProductId], [ProductName], [Quantity], [UnitPrice])
SELECT b.[BasketId],
       TRY_CONVERT(int, productJson.[value]),
       COALESCE(product.[ProductName], CONCAT(N'Product #', productJson.[value])),
       TRY_CONVERT(int, countJson.[value]),
       NULL
FROM [Baskets] AS b
CROSS APPLY OPENJSON(b.[ProductId]) AS productJson
CROSS APPLY OPENJSON(b.[Count]) AS countJson
LEFT JOIN [Products] AS product ON product.[ProductId] = TRY_CONVERT(int, productJson.[value])
WHERE countJson.[key] = productJson.[key]
  AND TRY_CONVERT(int, productJson.[value]) IS NOT NULL
  AND TRY_CONVERT(int, countJson.[value]) > 0;
");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "BasketItems");
        }
    }
}