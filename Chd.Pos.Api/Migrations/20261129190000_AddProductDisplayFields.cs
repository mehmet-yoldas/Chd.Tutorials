using Chd.Pos.Api.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chd.Pos.Api.Migrations
{
    [DbContext(typeof(PosDbContext))]
    [Migration("20261129190000_AddProductDisplayFields")]
    public partial class AddProductDisplayFields : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CategoryTreeId",
                table: "Products",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ConfigurationSteps",
                table: "Products",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DisplayColor",
                table: "Products",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GalleryImageUrl",
                table: "Products",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LabelTags",
                table: "Products",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LongDescription",
                table: "Products",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PromotionRange",
                table: "Products",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RelatedProductId",
                table: "Products",
                type: "integer",
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "CategoryTreeId", table: "Products");
            migrationBuilder.DropColumn(name: "ConfigurationSteps", table: "Products");
            migrationBuilder.DropColumn(name: "DisplayColor", table: "Products");
            migrationBuilder.DropColumn(name: "GalleryImageUrl", table: "Products");
            migrationBuilder.DropColumn(name: "LabelTags", table: "Products");
            migrationBuilder.DropColumn(name: "LongDescription", table: "Products");
            migrationBuilder.DropColumn(name: "PromotionRange", table: "Products");
            migrationBuilder.DropColumn(name: "RelatedProductId", table: "Products");
        }
    }
}
