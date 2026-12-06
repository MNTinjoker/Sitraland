using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SitraLand_Api.Data;
#nullable disable
namespace SitraLand_Api.Migrations;
[DbContext(typeof(DatabaseContext))]
[Migration("20261206210000_AddCustomProductCollections")]
public partial class AddCustomProductCollections : Migration
{
 protected override void Up(MigrationBuilder migrationBuilder)
 {
  migrationBuilder.CreateTable(name: "CustomProductCollections", columns: table => new {
   CollectionId = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
   Title = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
   Subtitle = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
   IsActive = table.Column<bool>(type: "bit", nullable: false), SortOrder = table.Column<int>(type: "int", nullable: false),
   DisplayMode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false), CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
  }, constraints: table => table.PrimaryKey("PK_CustomProductCollections", x => x.CollectionId));
  migrationBuilder.CreateTable(name: "CustomProductCollectionItems", columns: table => new {
   CollectionId = table.Column<int>(type: "int", nullable: false), ProductId = table.Column<int>(type: "int", nullable: false), SortOrder = table.Column<int>(type: "int", nullable: false)
  }, constraints: table => {
   table.PrimaryKey("PK_CustomProductCollectionItems", x => new { x.CollectionId, x.ProductId });
   table.ForeignKey(name: "FK_CustomProductCollectionItems_CustomProductCollections_CollectionId", column: x => x.CollectionId, principalTable: "CustomProductCollections", principalColumn: "CollectionId", onDelete: ReferentialAction.Cascade);
   table.ForeignKey(name: "FK_CustomProductCollectionItems_Products_ProductId", column: x => x.ProductId, principalTable: "Products", principalColumn: "ProductId", onDelete: ReferentialAction.Cascade);
  });
  migrationBuilder.CreateIndex(name: "IX_CustomProductCollections_IsActive_SortOrder", table: "CustomProductCollections", columns: new[] { "IsActive", "SortOrder" });
  migrationBuilder.CreateIndex(name: "IX_CustomProductCollectionItems_ProductId_CollectionId", table: "CustomProductCollectionItems", columns: new[] { "ProductId", "CollectionId" });
 }
 protected override void Down(MigrationBuilder migrationBuilder) { migrationBuilder.DropTable(name: "CustomProductCollectionItems"); migrationBuilder.DropTable(name: "CustomProductCollections"); }
}