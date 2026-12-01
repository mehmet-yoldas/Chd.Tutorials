using System.Reflection;
using FluentMigrator;

namespace Chd.Purchasing.Workflow.Migrations;

[Migration(2026113001, "Mehmet Yoldaş")]
public sealed class PurchaseWorkflowDefinition : Migration
{
    public override void Up()
    {
        var json = ReadJson().Replace("'", "''");
        Execute.Sql($"""
            INSERT INTO "Workflow".workflow_definitions
                (id, name, description, version, is_active, root_node_json, created_at, created_by)
            SELECT
                'purchase-approval',
                'Purchase approval',
                'The same purchase screens. Amount, department, urgency, international and revision rules choose the next step.',
                1,
                true,
                '{json}',
                NOW(),
                'GeneralManager'
            WHERE NOT EXISTS (
                SELECT 1 FROM "Workflow".workflow_definitions WHERE id = 'purchase-approval'
            );
            """);
    }

    public override void Down()
    {
        Execute.Sql("""DELETE FROM "Workflow".workflow_definitions WHERE id = 'purchase-approval';""");
    }

    private static string ReadJson()
    {
        var assembly = typeof(PurchaseWorkflowDefinition).Assembly;
        var name = assembly.GetManifestResourceNames().Single(item => item.EndsWith("purchase-approval.json", StringComparison.Ordinal));
        using var stream = assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException("purchase-approval.json is missing from the assembly.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().Trim().TrimStart('\uFEFF');
    }
}
