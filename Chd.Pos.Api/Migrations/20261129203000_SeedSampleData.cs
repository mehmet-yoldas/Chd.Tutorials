using Chd.Pos.Api.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chd.Pos.Api.Migrations
{
    [DbContext(typeof(PosDbContext))]
    [Migration("20261129203000_SeedSampleData")]
    public partial class SeedSampleData : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                INSERT INTO "Suppliers" ("Name", "ContactPerson", "Email", "Phone", "Address", "TaxNumber", "CreatedAt", "IsDeleted")
                SELECT 'Northwind Supply', 'Ada Lovelace', 'ada@northwind.example', '+1 555 0100', '12 Harbor Street', 'NW-100', TIMESTAMPTZ '2026-01-15 09:00:00+00', FALSE
                WHERE NOT EXISTS (SELECT 1 FROM "Suppliers" WHERE "Name" = 'Northwind Supply');

                INSERT INTO "Suppliers" ("Name", "ContactPerson", "Email", "Phone", "Address", "TaxNumber", "CreatedAt", "IsDeleted")
                SELECT 'Paper Mill Co', 'Kenji Sato', 'kenji@papermill.example', '+1 555 0142', '4 Oak Avenue', 'PM-200', TIMESTAMPTZ '2026-01-15 09:00:00+00', FALSE
                WHERE NOT EXISTS (SELECT 1 FROM "Suppliers" WHERE "Name" = 'Paper Mill Co');

                INSERT INTO "Categories" ("Name", "Description", "ParentCategoryId", "CreatedAt", "IsDeleted")
                SELECT 'Store', 'Sample catalog', NULL, TIMESTAMPTZ '2026-01-15 09:00:00+00', FALSE
                WHERE NOT EXISTS (SELECT 1 FROM "Categories" WHERE "Name" = 'Store');

                INSERT INTO "Categories" ("Name", "Description", "ParentCategoryId", "CreatedAt", "IsDeleted")
                SELECT 'Beverages', 'Drinks', parent."Id", TIMESTAMPTZ '2026-01-15 09:00:00+00', FALSE
                FROM "Categories" parent
                WHERE parent."Name" = 'Store'
                  AND NOT EXISTS (SELECT 1 FROM "Categories" WHERE "Name" = 'Beverages');

                INSERT INTO "Categories" ("Name", "Description", "ParentCategoryId", "CreatedAt", "IsDeleted")
                SELECT 'Stationery', 'Notebooks and paper', parent."Id", TIMESTAMPTZ '2026-01-15 09:00:00+00', FALSE
                FROM "Categories" parent
                WHERE parent."Name" = 'Store'
                  AND NOT EXISTS (SELECT 1 FROM "Categories" WHERE "Name" = 'Stationery');

                INSERT INTO "Customers" ("FirstName", "LastName", "Email", "Phone", "Address", "TaxNumber", "CreatedAt", "IsDeleted")
                SELECT 'Maya', 'Chen', 'maya.chen@example.com', '+1 555 0170', '18 Market Street', 'MC-170', TIMESTAMPTZ '2026-01-15 09:00:00+00', FALSE
                WHERE NOT EXISTS (SELECT 1 FROM "Customers" WHERE "Email" = 'maya.chen@example.com');

                INSERT INTO "Customers" ("FirstName", "LastName", "Email", "Phone", "Address", "TaxNumber", "CreatedAt", "IsDeleted")
                SELECT 'Jonas', 'Berg', 'jonas.berg@example.com', '+1 555 0171', '9 River Road', 'JB-171', TIMESTAMPTZ '2026-01-15 09:00:00+00', FALSE
                WHERE NOT EXISTS (SELECT 1 FROM "Customers" WHERE "Email" = 'jonas.berg@example.com');

                INSERT INTO "Products" (
                    "Name", "Description", "Barcode", "SKU", "Price", "CostPrice", "StockQuantity", "MinStockLevel", "Unit",
                    "CategoryId", "SupplierId", "Status", "IsFeatured", "IsTaxable", "ImageUrl", "Tags",
                    "ExpiryDate", "ManufacturingDate", "CreatedAt", "IsDeleted",
                    "LongDescription", "LabelTags", "GalleryImageUrl", "PromotionRange", "DisplayColor",
                    "CategoryTreeId", "ConfigurationSteps")
                SELECT
                    'House Blend Coffee', '250 g bag', '8690000000011', 'COF-250', 12.50, 6.40, 40, 8, 'bag',
                    category."Id", supplier."Id", 'Active', TRUE, TRUE, 'house-blend.jpg', 'organic',
                    TIMESTAMPTZ '2027-06-01 00:00:00+00', TIMESTAMPTZ '2026-01-02 00:00:00+00', TIMESTAMPTZ '2026-01-15 09:00:00+00', FALSE,
                    'Fresh roasted beans for the sample screen.', 'New, Featured', 'house-blend.jpg', '2026-03-01|2026-03-31', '#6F4E37',
                    category."Id", 'Roast, Grind, Brew'
                FROM "Categories" category, "Suppliers" supplier
                WHERE category."Name" = 'Beverages'
                  AND supplier."Name" = 'Northwind Supply'
                  AND NOT EXISTS (SELECT 1 FROM "Products" WHERE "Name" = 'House Blend Coffee');

                INSERT INTO "Products" (
                    "Name", "Description", "Barcode", "SKU", "Price", "CostPrice", "StockQuantity", "MinStockLevel", "Unit",
                    "CategoryId", "SupplierId", "Status", "IsFeatured", "IsTaxable", "ImageUrl", "Tags",
                    "ExpiryDate", "ManufacturingDate", "CreatedAt", "IsDeleted",
                    "LongDescription", "LabelTags", "GalleryImageUrl", "PromotionRange", "DisplayColor",
                    "CategoryTreeId", "ConfigurationSteps")
                SELECT
                    'Orange Juice', '1 L bottle', '8690000000028', 'JUC-1L', 3.75, 1.80, 80, 12, 'bottle',
                    category."Id", supplier."Id", 'Active', FALSE, TRUE, 'orange-juice.jpg', 'sale',
                    TIMESTAMPTZ '2026-12-01 00:00:00+00', TIMESTAMPTZ '2026-02-01 00:00:00+00', TIMESTAMPTZ '2026-01-15 09:00:00+00', FALSE,
                    'Chilled juice shown with its display color.', 'Sale', 'orange-juice.jpg', '2026-04-01|2026-04-15', '#FF9800',
                    category."Id", 'Press, Bottle, Chill'
                FROM "Categories" category, "Suppliers" supplier
                WHERE category."Name" = 'Beverages'
                  AND supplier."Name" = 'Northwind Supply'
                  AND NOT EXISTS (SELECT 1 FROM "Products" WHERE "Name" = 'Orange Juice');

                INSERT INTO "Products" (
                    "Name", "Description", "Barcode", "SKU", "Price", "CostPrice", "StockQuantity", "MinStockLevel", "Unit",
                    "CategoryId", "SupplierId", "Status", "IsFeatured", "IsTaxable", "ImageUrl", "Tags",
                    "ExpiryDate", "ManufacturingDate", "CreatedAt", "IsDeleted",
                    "LongDescription", "LabelTags", "GalleryImageUrl", "PromotionRange", "DisplayColor",
                    "CategoryTreeId", "ConfigurationSteps")
                SELECT
                    'Field Notebook', 'A5 lined notebook', '8690000000035', 'NB-A5', 6.90, 2.10, 25, 5, 'piece',
                    category."Id", supplier."Id", 'Active', TRUE, TRUE, 'field-notebook.jpg', 'featured',
                    NULL, TIMESTAMPTZ '2026-01-10 00:00:00+00', TIMESTAMPTZ '2026-01-15 09:00:00+00', FALSE,
                    'Sample notebook with a blue display color.', 'Featured', 'field-notebook.jpg', '2026-05-01|2026-05-31', '#1565C0',
                    category."Id", 'Print, Bind, Pack'
                FROM "Categories" category, "Suppliers" supplier
                WHERE category."Name" = 'Stationery'
                  AND supplier."Name" = 'Paper Mill Co'
                  AND NOT EXISTS (SELECT 1 FROM "Products" WHERE "Name" = 'Field Notebook');

                UPDATE "Products" AS product
                SET "RelatedProductId" = related."Id"
                FROM "Products" AS related
                WHERE product."Name" = 'House Blend Coffee'
                  AND related."Name" = 'Orange Juice'
                  AND product."RelatedProductId" IS NULL;

                UPDATE "Products" AS product
                SET "RelatedProductId" = related."Id"
                FROM "Products" AS related
                WHERE product."Name" = 'Orange Juice'
                  AND related."Name" = 'House Blend Coffee'
                  AND product."RelatedProductId" IS NULL;
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                UPDATE "Products" SET "RelatedProductId" = NULL
                WHERE "RelatedProductId" IN (
                    SELECT "Id" FROM "Products"
                    WHERE "Name" IN ('House Blend Coffee', 'Orange Juice', 'Field Notebook'));

                DELETE FROM "Products"
                WHERE "Name" IN ('House Blend Coffee', 'Orange Juice', 'Field Notebook');

                UPDATE "Products" SET "CategoryId" = NULL
                WHERE "CategoryId" IN (
                    SELECT "Id" FROM "Categories"
                    WHERE "Name" IN ('Beverages', 'Stationery', 'Store'));

                UPDATE "Products" SET "CategoryTreeId" = NULL
                WHERE "CategoryTreeId" IN (
                    SELECT "Id" FROM "Categories"
                    WHERE "Name" IN ('Beverages', 'Stationery', 'Store'));

                UPDATE "Products" SET "SupplierId" = NULL
                WHERE "SupplierId" IN (
                    SELECT "Id" FROM "Suppliers"
                    WHERE "Name" IN ('Northwind Supply', 'Paper Mill Co'));

                UPDATE "Categories" SET "ParentCategoryId" = NULL
                WHERE "Name" IN ('Beverages', 'Stationery');

                DELETE FROM "Categories" WHERE "Name" IN ('Beverages', 'Stationery');
                DELETE FROM "Categories" WHERE "Name" = 'Store';
                DELETE FROM "Customers" WHERE "Email" IN ('maya.chen@example.com', 'jonas.berg@example.com');
                DELETE FROM "Suppliers" WHERE "Name" IN ('Northwind Supply', 'Paper Mill Co');
                """);
        }
    }
}
