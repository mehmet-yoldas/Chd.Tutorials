using FluentMigrator;

namespace Chd.Pos.Api.Migrations.Chd;

[Migration(1000000, "Mehmet Yoldaş")]
public class DataChanges1 : Migration
{
    public override void Up()
    {
        Execute.Sql(
            """
            INSERT INTO "Suppliers" ("Name", "ContactPerson", "Email", "Phone", "Address", "TaxNumber", "CreatedAt", "IsDeleted")
            VALUES
                ('Karadeniz Gıda', 'Ali Kaya', 'ali@karadenizgida.com', '0464 111 20 20', 'Rize', '1234567890', TIMESTAMPTZ '2026-01-15 09:00:00+00', FALSE),
                ('Taner Kırtasiye', 'Taner Acar', 'taner@tanerkirtasiye.com', '0312 222 30 30', 'Ankara', '0987654321', TIMESTAMPTZ '2026-01-15 09:00:00+00', FALSE);

            INSERT INTO "Categories" ("Name", "Description", "ParentCategoryId", "CreatedAt", "IsDeleted")
            VALUES ('Market', NULL, NULL, TIMESTAMPTZ '2026-01-15 09:00:00+00', FALSE);

            INSERT INTO "Categories" ("Name", "Description", "ParentCategoryId", "CreatedAt", "IsDeleted")
            SELECT 'İçecek', NULL, "Id", TIMESTAMPTZ '2026-01-15 09:00:00+00', FALSE
            FROM "Categories" WHERE "Name" = 'Market';

            INSERT INTO "Categories" ("Name", "Description", "ParentCategoryId", "CreatedAt", "IsDeleted")
            SELECT 'Kırtasiye', NULL, "Id", TIMESTAMPTZ '2026-01-15 09:00:00+00', FALSE
            FROM "Categories" WHERE "Name" = 'Market';

            INSERT INTO "Customers" ("FirstName", "LastName", "Email", "Phone", "Address", "TaxNumber", "CreatedAt", "IsDeleted")
            VALUES
                ('Ayşe', 'Yılmaz', 'ayse.yilmaz@example.com', '0532 000 11 22', 'Kadıköy', '1111111111', TIMESTAMPTZ '2026-01-15 09:00:00+00', FALSE),
                ('Mehmet', 'Demir', 'mehmet.demir@example.com', '0533 000 33 44', 'Çankaya', '2222222222', TIMESTAMPTZ '2026-01-15 09:00:00+00', FALSE);

            INSERT INTO "Products" (
                "Name", "Description", "Barcode", "SKU", "Price", "CostPrice", "StockQuantity", "MinStockLevel", "Unit",
                "CategoryId", "SupplierId", "Status", "IsFeatured", "IsTaxable", "ImageUrl",
                "ExpiryDate", "ManufacturingDate", "CreatedAt", "IsDeleted",
                "LabelTags", "GalleryImageUrl", "PromotionRange", "DisplayColor",
                "CategoryTreeId", "ConfigurationSteps")
            SELECT
                'Türk Kahvesi', '100 g', '8690000000011', 'KAHVE-100', 90, 55, 40, 8, 'adet',
                category."Id", supplier."Id", 'Active', TRUE, TRUE, 'turk-kahvesi.jpg',
                TIMESTAMPTZ '2027-06-01 00:00:00+00', TIMESTAMPTZ '2026-01-02 00:00:00+00', TIMESTAMPTZ '2026-01-15 09:00:00+00', FALSE,
                'Yeni', 'turk-kahvesi.jpg', '2026-03-01|2026-03-31', '#6F4E37',
                category."Id", 'Çek, demle'
            FROM "Categories" category, "Suppliers" supplier
            WHERE category."Name" = 'İçecek' AND supplier."Name" = 'Karadeniz Gıda';

            INSERT INTO "Products" (
                "Name", "Description", "Barcode", "SKU", "Price", "CostPrice", "StockQuantity", "MinStockLevel", "Unit",
                "CategoryId", "SupplierId", "Status", "IsFeatured", "IsTaxable", "ImageUrl",
                "ExpiryDate", "ManufacturingDate", "CreatedAt", "IsDeleted",
                "LabelTags", "GalleryImageUrl", "PromotionRange", "DisplayColor",
                "CategoryTreeId", "ConfigurationSteps")
            SELECT
                'Çay', '1 kg', '8690000000028', 'CAY-1', 120, 70, 80, 12, 'adet',
                category."Id", supplier."Id", 'Active', FALSE, TRUE, 'cay.jpg',
                TIMESTAMPTZ '2027-12-01 00:00:00+00', TIMESTAMPTZ '2026-02-01 00:00:00+00', TIMESTAMPTZ '2026-01-15 09:00:00+00', FALSE,
                'İndirim', 'cay.jpg', '2026-04-01|2026-04-15', '#2E7D32',
                category."Id", 'Demle'
            FROM "Categories" category, "Suppliers" supplier
            WHERE category."Name" = 'İçecek' AND supplier."Name" = 'Karadeniz Gıda';

            INSERT INTO "Products" (
                "Name", "Description", "Barcode", "SKU", "Price", "CostPrice", "StockQuantity", "MinStockLevel", "Unit",
                "CategoryId", "SupplierId", "Status", "IsFeatured", "IsTaxable", "ImageUrl",
                "ManufacturingDate", "CreatedAt", "IsDeleted",
                "GalleryImageUrl", "PromotionRange", "DisplayColor", "CategoryTreeId")
            SELECT
                'Defter', 'A5', '8690000000035', 'DEF-A5', 25, 12, 25, 5, 'adet',
                category."Id", supplier."Id", 'Active', TRUE, TRUE, 'defter.jpg',
                TIMESTAMPTZ '2026-01-10 00:00:00+00', TIMESTAMPTZ '2026-01-15 09:00:00+00', FALSE,
                'defter.jpg', '2026-05-01|2026-05-31', '#1565C0', category."Id"
            FROM "Categories" category, "Suppliers" supplier
            WHERE category."Name" = 'Kırtasiye' AND supplier."Name" = 'Taner Kırtasiye';

            UPDATE "Products" AS product
            SET "RelatedProductId" = related."Id"
            FROM "Products" AS related
            WHERE product."Name" = 'Türk Kahvesi' AND related."Name" = 'Çay';

            UPDATE "Products" AS product
            SET "RelatedProductId" = related."Id"
            FROM "Products" AS related
            WHERE product."Name" = 'Çay' AND related."Name" = 'Türk Kahvesi';
            """);
    }

    public override void Down()
    {
        Execute.Sql(
            """
            UPDATE "Products" SET "RelatedProductId" = NULL
            WHERE "Name" IN ('Türk Kahvesi', 'Çay');

            DELETE FROM "Products" WHERE "Name" IN ('Türk Kahvesi', 'Çay', 'Defter');
            DELETE FROM "Categories" WHERE "Name" IN ('İçecek', 'Kırtasiye');
            DELETE FROM "Categories" WHERE "Name" = 'Market';
            DELETE FROM "Customers" WHERE "Email" IN ('ayse.yilmaz@example.com', 'mehmet.demir@example.com');
            DELETE FROM "Suppliers" WHERE "Name" IN ('Karadeniz Gıda', 'Taner Kırtasiye');
            """);
    }
}
