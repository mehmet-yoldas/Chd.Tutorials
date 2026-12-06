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
                SELECT 'Karadeniz Gıda', 'Ali Kaya', 'ali@karadenizgida.com', '0464 111 20 20', 'Rize', '1234567890', TIMESTAMPTZ '2026-01-15 09:00:00+00', FALSE
                WHERE NOT EXISTS (SELECT 1 FROM "Suppliers" WHERE "Name" = 'Karadeniz Gıda');

                INSERT INTO "Suppliers" ("Name", "ContactPerson", "Email", "Phone", "Address", "TaxNumber", "CreatedAt", "IsDeleted")
                SELECT 'Taner Kırtasiye', 'Taner Acar', 'taner@tanerkirtasiye.com', '0312 222 30 30', 'Ankara', '0987654321', TIMESTAMPTZ '2026-01-15 09:00:00+00', FALSE
                WHERE NOT EXISTS (SELECT 1 FROM "Suppliers" WHERE "Name" = 'Taner Kırtasiye');

                INSERT INTO "Categories" ("Name", "Description", "ParentCategoryId", "CreatedAt", "IsDeleted")
                SELECT 'Market', NULL, NULL, TIMESTAMPTZ '2026-01-15 09:00:00+00', FALSE
                WHERE NOT EXISTS (SELECT 1 FROM "Categories" WHERE "Name" = 'Market');

                INSERT INTO "Categories" ("Name", "Description", "ParentCategoryId", "CreatedAt", "IsDeleted")
                SELECT 'İçecek', NULL, parent."Id", TIMESTAMPTZ '2026-01-15 09:00:00+00', FALSE
                FROM "Categories" parent
                WHERE parent."Name" = 'Market'
                  AND NOT EXISTS (SELECT 1 FROM "Categories" WHERE "Name" = 'İçecek');

                INSERT INTO "Categories" ("Name", "Description", "ParentCategoryId", "CreatedAt", "IsDeleted")
                SELECT 'Kırtasiye', NULL, parent."Id", TIMESTAMPTZ '2026-01-15 09:00:00+00', FALSE
                FROM "Categories" parent
                WHERE parent."Name" = 'Market'
                  AND NOT EXISTS (SELECT 1 FROM "Categories" WHERE "Name" = 'Kırtasiye');

                INSERT INTO "Customers" ("FirstName", "LastName", "Email", "Phone", "Address", "TaxNumber", "CreatedAt", "IsDeleted")
                SELECT 'Ayşe', 'Yılmaz', 'ayse.yilmaz@example.com', '0532 000 11 22', 'Kadıköy', '1111111111', TIMESTAMPTZ '2026-01-15 09:00:00+00', FALSE
                WHERE NOT EXISTS (SELECT 1 FROM "Customers" WHERE "Email" = 'ayse.yilmaz@example.com');

                INSERT INTO "Customers" ("FirstName", "LastName", "Email", "Phone", "Address", "TaxNumber", "CreatedAt", "IsDeleted")
                SELECT 'Mehmet', 'Demir', 'mehmet.demir@example.com', '0533 000 33 44', 'Çankaya', '2222222222', TIMESTAMPTZ '2026-01-15 09:00:00+00', FALSE
                WHERE NOT EXISTS (SELECT 1 FROM "Customers" WHERE "Email" = 'mehmet.demir@example.com');

                INSERT INTO "Products" (
                    "Name", "Description", "Barcode", "SKU", "Price", "CostPrice", "StockQuantity", "MinStockLevel", "Unit",
                    "CategoryId", "SupplierId", "Status", "IsFeatured", "IsTaxable", "ImageUrl", "Tags",
                    "ExpiryDate", "ManufacturingDate", "CreatedAt", "IsDeleted",
                    "LongDescription", "LabelTags", "GalleryImageUrl", "PromotionRange", "DisplayColor",
                    "CategoryTreeId", "ConfigurationSteps")
                SELECT
                    'Türk Kahvesi', '100 g', '8690000000011', 'KAHVE-100', 90, 55, 40, 8, 'adet',
                    category."Id", supplier."Id", 'Active', TRUE, TRUE, 'turk-kahvesi.jpg', NULL,
                    TIMESTAMPTZ '2027-06-01 00:00:00+00', TIMESTAMPTZ '2026-01-02 00:00:00+00', TIMESTAMPTZ '2026-01-15 09:00:00+00', FALSE,
                    NULL, 'Yeni', 'turk-kahvesi.jpg', '2026-03-01|2026-03-31', '#6F4E37',
                    category."Id", 'Çek, demle'
                FROM "Categories" category, "Suppliers" supplier
                WHERE category."Name" = 'İçecek'
                  AND supplier."Name" = 'Karadeniz Gıda'
                  AND NOT EXISTS (SELECT 1 FROM "Products" WHERE "Name" = 'Türk Kahvesi');

                INSERT INTO "Products" (
                    "Name", "Description", "Barcode", "SKU", "Price", "CostPrice", "StockQuantity", "MinStockLevel", "Unit",
                    "CategoryId", "SupplierId", "Status", "IsFeatured", "IsTaxable", "ImageUrl", "Tags",
                    "ExpiryDate", "ManufacturingDate", "CreatedAt", "IsDeleted",
                    "LongDescription", "LabelTags", "GalleryImageUrl", "PromotionRange", "DisplayColor",
                    "CategoryTreeId", "ConfigurationSteps")
                SELECT
                    'Çay', '1 kg', '8690000000028', 'CAY-1', 120, 70, 80, 12, 'adet',
                    category."Id", supplier."Id", 'Active', FALSE, TRUE, 'cay.jpg', NULL,
                    TIMESTAMPTZ '2027-12-01 00:00:00+00', TIMESTAMPTZ '2026-02-01 00:00:00+00', TIMESTAMPTZ '2026-01-15 09:00:00+00', FALSE,
                    NULL, 'İndirim', 'cay.jpg', '2026-04-01|2026-04-15', '#2E7D32',
                    category."Id", 'Demle'
                FROM "Categories" category, "Suppliers" supplier
                WHERE category."Name" = 'İçecek'
                  AND supplier."Name" = 'Karadeniz Gıda'
                  AND NOT EXISTS (SELECT 1 FROM "Products" WHERE "Name" = 'Çay');

                INSERT INTO "Products" (
                    "Name", "Description", "Barcode", "SKU", "Price", "CostPrice", "StockQuantity", "MinStockLevel", "Unit",
                    "CategoryId", "SupplierId", "Status", "IsFeatured", "IsTaxable", "ImageUrl", "Tags",
                    "ExpiryDate", "ManufacturingDate", "CreatedAt", "IsDeleted",
                    "LongDescription", "LabelTags", "GalleryImageUrl", "PromotionRange", "DisplayColor",
                    "CategoryTreeId", "ConfigurationSteps")
                SELECT
                    'Defter', 'A5', '8690000000035', 'DEF-A5', 25, 12, 25, 5, 'adet',
                    category."Id", supplier."Id", 'Active', TRUE, TRUE, 'defter.jpg', NULL,
                    NULL, TIMESTAMPTZ '2026-01-10 00:00:00+00', TIMESTAMPTZ '2026-01-15 09:00:00+00', FALSE,
                    NULL, NULL, 'defter.jpg', '2026-05-01|2026-05-31', '#1565C0',
                    category."Id", NULL
                FROM "Categories" category, "Suppliers" supplier
                WHERE category."Name" = 'Kırtasiye'
                  AND supplier."Name" = 'Taner Kırtasiye'
                  AND NOT EXISTS (SELECT 1 FROM "Products" WHERE "Name" = 'Defter');

                UPDATE "Products" AS product
                SET "RelatedProductId" = related."Id"
                FROM "Products" AS related
                WHERE product."Name" = 'Türk Kahvesi'
                  AND related."Name" = 'Çay'
                  AND product."RelatedProductId" IS NULL;

                UPDATE "Products" AS product
                SET "RelatedProductId" = related."Id"
                FROM "Products" AS related
                WHERE product."Name" = 'Çay'
                  AND related."Name" = 'Türk Kahvesi'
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
                    WHERE "Name" IN ('House Blend Coffee', 'Orange Juice', 'Field Notebook', 'Türk Kahvesi', 'Çay', 'Defter'));

                DELETE FROM "Products"
                WHERE "Name" IN ('House Blend Coffee', 'Orange Juice', 'Field Notebook', 'Türk Kahvesi', 'Çay', 'Defter');

                UPDATE "Products" SET "CategoryId" = NULL
                WHERE "CategoryId" IN (
                    SELECT "Id" FROM "Categories"
                    WHERE "Name" IN ('Beverages', 'Stationery', 'Store', 'İçecek', 'Kırtasiye', 'Market'));

                UPDATE "Products" SET "CategoryTreeId" = NULL
                WHERE "CategoryTreeId" IN (
                    SELECT "Id" FROM "Categories"
                    WHERE "Name" IN ('Beverages', 'Stationery', 'Store', 'İçecek', 'Kırtasiye', 'Market'));

                UPDATE "Products" SET "SupplierId" = NULL
                WHERE "SupplierId" IN (
                    SELECT "Id" FROM "Suppliers"
                    WHERE "Name" IN ('Northwind Supply', 'Paper Mill Co', 'Karadeniz Gıda', 'Taner Kırtasiye'));

                UPDATE "Categories" SET "ParentCategoryId" = NULL
                WHERE "Name" IN ('Beverages', 'Stationery', 'İçecek', 'Kırtasiye');

                DELETE FROM "Categories" WHERE "Name" IN ('Beverages', 'Stationery', 'İçecek', 'Kırtasiye');
                DELETE FROM "Categories" WHERE "Name" IN ('Store', 'Market');
                DELETE FROM "Customers" WHERE "Email" IN ('maya.chen@example.com', 'jonas.berg@example.com', 'ayse.yilmaz@example.com', 'mehmet.demir@example.com');
                DELETE FROM "Suppliers" WHERE "Name" IN ('Northwind Supply', 'Paper Mill Co', 'Karadeniz Gıda', 'Taner Kırtasiye');
                """);
        }
    }
}
