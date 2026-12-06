using Chd.Pos.Api.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chd.Pos.Api.Migrations
{
    [DbContext(typeof(PosDbContext))]
    [Migration("20261129220000_UseTurkishSampleProducts")]
    public partial class UseTurkishSampleProducts : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                UPDATE "Suppliers"
                SET "Name" = 'Karadeniz Gıda', "ContactPerson" = 'Ali Kaya', "Email" = 'ali@karadenizgida.com',
                    "Phone" = '0464 111 20 20', "Address" = 'Rize', "TaxNumber" = '1234567890'
                WHERE "Name" = 'Northwind Supply';

                UPDATE "Suppliers"
                SET "Name" = 'Taner Kırtasiye', "ContactPerson" = 'Taner Acar', "Email" = 'taner@tanerkirtasiye.com',
                    "Phone" = '0312 222 30 30', "Address" = 'Ankara', "TaxNumber" = '0987654321'
                WHERE "Name" = 'Paper Mill Co';

                UPDATE "Categories" SET "Name" = 'Market', "Description" = NULL WHERE "Name" = 'Store';
                UPDATE "Categories" SET "Name" = 'İçecek', "Description" = NULL WHERE "Name" = 'Beverages';
                UPDATE "Categories" SET "Name" = 'Kırtasiye', "Description" = NULL WHERE "Name" = 'Stationery';

                UPDATE "Customers"
                SET "FirstName" = 'Ayşe', "LastName" = 'Yılmaz', "Email" = 'ayse.yilmaz@example.com',
                    "Phone" = '0532 000 11 22', "Address" = 'Kadıköy', "TaxNumber" = '1111111111'
                WHERE "Email" = 'maya.chen@example.com';

                UPDATE "Customers"
                SET "FirstName" = 'Mehmet', "LastName" = 'Demir', "Email" = 'mehmet.demir@example.com',
                    "Phone" = '0533 000 33 44', "Address" = 'Çankaya', "TaxNumber" = '2222222222'
                WHERE "Email" = 'jonas.berg@example.com';

                UPDATE "Products"
                SET "Name" = 'Türk Kahvesi', "Description" = '100 g', "SKU" = 'KAHVE-100', "Price" = 90, "CostPrice" = 55,
                    "Unit" = 'adet', "ImageUrl" = 'turk-kahvesi.jpg', "Tags" = NULL, "LongDescription" = NULL,
                    "LabelTags" = 'Yeni', "GalleryImageUrl" = 'turk-kahvesi.jpg', "DisplayColor" = '#6F4E37',
                    "ConfigurationSteps" = 'Çek, demle'
                WHERE "Name" = 'House Blend Coffee';

                UPDATE "Products"
                SET "Name" = 'Çay', "Description" = '1 kg', "SKU" = 'CAY-1', "Price" = 120, "CostPrice" = 70,
                    "Unit" = 'adet', "ImageUrl" = 'cay.jpg', "Tags" = NULL, "LongDescription" = NULL,
                    "LabelTags" = 'İndirim', "GalleryImageUrl" = 'cay.jpg', "DisplayColor" = '#2E7D32',
                    "ConfigurationSteps" = 'Demle'
                WHERE "Name" = 'Orange Juice';

                UPDATE "Products"
                SET "Name" = 'Defter', "Description" = 'A5', "SKU" = 'DEF-A5', "Price" = 25, "CostPrice" = 12,
                    "Unit" = 'adet', "ImageUrl" = 'defter.jpg', "Tags" = NULL, "LongDescription" = NULL,
                    "LabelTags" = NULL, "GalleryImageUrl" = 'defter.jpg', "ConfigurationSteps" = NULL
                WHERE "Name" = 'Field Notebook';
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                UPDATE "Products" SET "Name" = 'House Blend Coffee' WHERE "Name" = 'Türk Kahvesi';
                UPDATE "Products" SET "Name" = 'Orange Juice' WHERE "Name" = 'Çay';
                UPDATE "Products" SET "Name" = 'Field Notebook' WHERE "Name" = 'Defter';
                UPDATE "Categories" SET "Name" = 'Store' WHERE "Name" = 'Market';
                UPDATE "Categories" SET "Name" = 'Beverages' WHERE "Name" = 'İçecek';
                UPDATE "Categories" SET "Name" = 'Stationery' WHERE "Name" = 'Kırtasiye';
                UPDATE "Suppliers" SET "Name" = 'Northwind Supply' WHERE "Name" = 'Karadeniz Gıda';
                UPDATE "Suppliers" SET "Name" = 'Paper Mill Co' WHERE "Name" = 'Taner Kırtasiye';
                UPDATE "Customers" SET "Email" = 'maya.chen@example.com' WHERE "Email" = 'ayse.yilmaz@example.com';
                UPDATE "Customers" SET "Email" = 'jonas.berg@example.com' WHERE "Email" = 'mehmet.demir@example.com';
                """);
        }
    }
}
