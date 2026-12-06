using System.Data;
using FluentMigrator;

namespace Chd.Pos.Api.Migrations.Chd;

[Migration(1, "Mehmet Yoldaş")]
public class SchemaChanges1 : Migration
{
    public override void Up()
    {
        Create.Table("Suppliers")
            .WithColumn("Id").AsInt32().PrimaryKey().Identity()
            .WithColumn("CreatedAt").AsCustom("timestamp with time zone").NotNullable()
            .WithColumn("UpdatedAt").AsCustom("timestamp with time zone").Nullable()
            .WithColumn("IsDeleted").AsBoolean().NotNullable().WithDefaultValue(false)
            .WithColumn("Name").AsString(100).NotNullable()
            .WithColumn("ContactPerson").AsCustom("text").Nullable()
            .WithColumn("Email").AsCustom("text").Nullable()
            .WithColumn("Phone").AsCustom("text").Nullable()
            .WithColumn("Address").AsCustom("text").Nullable()
            .WithColumn("TaxNumber").AsCustom("text").Nullable();

        Create.Table("Categories")
            .WithColumn("Id").AsInt32().PrimaryKey().Identity()
            .WithColumn("CreatedAt").AsCustom("timestamp with time zone").NotNullable()
            .WithColumn("UpdatedAt").AsCustom("timestamp with time zone").Nullable()
            .WithColumn("IsDeleted").AsBoolean().NotNullable().WithDefaultValue(false)
            .WithColumn("Name").AsString(100).NotNullable()
            .WithColumn("Description").AsCustom("text").Nullable()
            .WithColumn("ParentCategoryId").AsInt32().Nullable();

        Create.ForeignKey("FK_Categories_ParentCategory")
            .FromTable("Categories").ForeignColumn("ParentCategoryId")
            .ToTable("Categories").PrimaryColumn("Id")
            .OnDelete(Rule.None);

        Create.Table("Customers")
            .WithColumn("Id").AsInt32().PrimaryKey().Identity()
            .WithColumn("CreatedAt").AsCustom("timestamp with time zone").NotNullable()
            .WithColumn("UpdatedAt").AsCustom("timestamp with time zone").Nullable()
            .WithColumn("IsDeleted").AsBoolean().NotNullable().WithDefaultValue(false)
            .WithColumn("FirstName").AsString(50).NotNullable()
            .WithColumn("LastName").AsString(50).NotNullable()
            .WithColumn("Email").AsCustom("text").Nullable()
            .WithColumn("Phone").AsCustom("text").Nullable()
            .WithColumn("Address").AsCustom("text").Nullable()
            .WithColumn("TaxNumber").AsCustom("text").Nullable();

        Create.Table("Products")
            .WithColumn("Id").AsInt32().PrimaryKey().Identity()
            .WithColumn("CreatedAt").AsCustom("timestamp with time zone").NotNullable()
            .WithColumn("UpdatedAt").AsCustom("timestamp with time zone").Nullable()
            .WithColumn("IsDeleted").AsBoolean().NotNullable().WithDefaultValue(false)
            .WithColumn("Name").AsString(100).NotNullable()
            .WithColumn("Description").AsCustom("text").Nullable()
            .WithColumn("Barcode").AsCustom("text").Nullable()
            .WithColumn("SKU").AsCustom("text").Nullable()
            .WithColumn("Price").AsDecimal(18, 2).NotNullable()
            .WithColumn("CostPrice").AsDecimal(18, 2).Nullable()
            .WithColumn("StockQuantity").AsInt32().NotNullable()
            .WithColumn("MinStockLevel").AsInt32().Nullable()
            .WithColumn("Unit").AsCustom("text").Nullable()
            .WithColumn("CategoryId").AsInt32().Nullable()
            .WithColumn("SupplierId").AsInt32().Nullable()
            .WithColumn("Status").AsCustom("text").NotNullable()
            .WithColumn("IsFeatured").AsBoolean().NotNullable()
            .WithColumn("IsTaxable").AsBoolean().NotNullable()
            .WithColumn("ImageUrl").AsCustom("text").Nullable()
            .WithColumn("Tags").AsCustom("text").Nullable()
            .WithColumn("ExpiryDate").AsCustom("timestamp with time zone").Nullable()
            .WithColumn("ManufacturingDate").AsCustom("timestamp with time zone").Nullable()
            .WithColumn("LongDescription").AsCustom("text").Nullable()
            .WithColumn("LabelTags").AsCustom("text").Nullable()
            .WithColumn("GalleryImageUrl").AsCustom("text").Nullable()
            .WithColumn("PromotionRange").AsCustom("text").Nullable()
            .WithColumn("DisplayColor").AsCustom("text").Nullable()
            .WithColumn("RelatedProductId").AsInt32().Nullable()
            .WithColumn("CategoryTreeId").AsInt32().Nullable()
            .WithColumn("ConfigurationSteps").AsCustom("text").Nullable();

        Create.ForeignKey("FK_Products_Category")
            .FromTable("Products").ForeignColumn("CategoryId")
            .ToTable("Categories").PrimaryColumn("Id")
            .OnDelete(Rule.SetNull);

        Create.ForeignKey("FK_Products_Supplier")
            .FromTable("Products").ForeignColumn("SupplierId")
            .ToTable("Suppliers").PrimaryColumn("Id");

        Create.Table("Sales")
            .WithColumn("Id").AsInt32().PrimaryKey().Identity()
            .WithColumn("CreatedAt").AsCustom("timestamp with time zone").NotNullable()
            .WithColumn("UpdatedAt").AsCustom("timestamp with time zone").Nullable()
            .WithColumn("IsDeleted").AsBoolean().NotNullable().WithDefaultValue(false)
            .WithColumn("InvoiceNumber").AsString(50).NotNullable()
            .WithColumn("SaleDate").AsCustom("timestamp with time zone").NotNullable()
            .WithColumn("CustomerId").AsInt32().Nullable()
            .WithColumn("TotalAmount").AsDecimal(18, 2).NotNullable()
            .WithColumn("DiscountAmount").AsDecimal(18, 2).NotNullable()
            .WithColumn("TaxAmount").AsDecimal(18, 2).NotNullable()
            .WithColumn("PaymentMethod").AsCustom("text").NotNullable()
            .WithColumn("Status").AsCustom("text").NotNullable();

        Create.ForeignKey("FK_Sales_Customer")
            .FromTable("Sales").ForeignColumn("CustomerId")
            .ToTable("Customers").PrimaryColumn("Id")
            .OnDelete(Rule.SetNull);

        Create.Table("SaleItems")
            .WithColumn("Id").AsInt32().PrimaryKey().Identity()
            .WithColumn("CreatedAt").AsCustom("timestamp with time zone").NotNullable()
            .WithColumn("UpdatedAt").AsCustom("timestamp with time zone").Nullable()
            .WithColumn("IsDeleted").AsBoolean().NotNullable().WithDefaultValue(false)
            .WithColumn("SaleId").AsInt32().NotNullable()
            .WithColumn("ProductId").AsInt32().NotNullable()
            .WithColumn("Quantity").AsInt32().NotNullable()
            .WithColumn("UnitPrice").AsDecimal(18, 2).NotNullable()
            .WithColumn("DiscountAmount").AsDecimal(18, 2).NotNullable()
            .WithColumn("TotalPrice").AsDecimal(18, 2).NotNullable();

        Create.ForeignKey("FK_SaleItems_Sale")
            .FromTable("SaleItems").ForeignColumn("SaleId")
            .ToTable("Sales").PrimaryColumn("Id")
            .OnDelete(Rule.Cascade);

        Create.ForeignKey("FK_SaleItems_Product")
            .FromTable("SaleItems").ForeignColumn("ProductId")
            .ToTable("Products").PrimaryColumn("Id")
            .OnDelete(Rule.None);

        Create.Table("StockMovements")
            .WithColumn("Id").AsInt32().PrimaryKey().Identity()
            .WithColumn("CreatedAt").AsCustom("timestamp with time zone").NotNullable()
            .WithColumn("UpdatedAt").AsCustom("timestamp with time zone").Nullable()
            .WithColumn("IsDeleted").AsBoolean().NotNullable().WithDefaultValue(false)
            .WithColumn("ProductId").AsInt32().NotNullable()
            .WithColumn("MovementType").AsCustom("text").NotNullable()
            .WithColumn("Quantity").AsInt32().NotNullable()
            .WithColumn("Reason").AsCustom("text").Nullable()
            .WithColumn("SupplierId").AsInt32().Nullable()
            .WithColumn("MovementDate").AsCustom("timestamp with time zone").NotNullable();

        Create.ForeignKey("FK_StockMovements_Product")
            .FromTable("StockMovements").ForeignColumn("ProductId")
            .ToTable("Products").PrimaryColumn("Id")
            .OnDelete(Rule.Cascade);

        Create.ForeignKey("FK_StockMovements_Supplier")
            .FromTable("StockMovements").ForeignColumn("SupplierId")
            .ToTable("Suppliers").PrimaryColumn("Id")
            .OnDelete(Rule.SetNull);
    }

    public override void Down()
    {
        Delete.Table("StockMovements");
        Delete.Table("SaleItems");
        Delete.Table("Sales");
        Delete.Table("Products");
        Delete.Table("Customers");
        Delete.Table("Categories");
        Delete.Table("Suppliers");
    }
}
