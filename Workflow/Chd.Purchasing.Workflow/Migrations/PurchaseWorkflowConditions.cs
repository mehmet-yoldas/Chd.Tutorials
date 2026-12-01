using System.Data;
using System.Text.Json.Nodes;
using FluentMigrator;

namespace Chd.Purchasing.Workflow.Migrations;

[Migration(2026120102, "Mehmet Yoldaş")]
public sealed class PurchaseWorkflowConditions : Migration
{
    public override void Up()
    {
        var json = ReadJson();
        Execute.Sql($"""
            UPDATE "Workflow".workflow_definitions
            SET root_node_json = '{json.Replace("'", "''")}',
                description = 'Amount, department, urgency, international and revision rules are conditions on the arrows.',
                version = version + 1,
                updated_at = NOW()
            WHERE id = 'purchase-approval';
            """);

        Execute.WithConnection((connection, transaction) =>
        {
            var root = JsonNode.Parse(json) ?? throw new InvalidOperationException("purchase-approval.json is empty.");
            using var select = connection.CreateCommand();
            select.Transaction = transaction;
            select.CommandText = """
                SELECT id, definition_snapshot_json
                FROM "Workflow".workflow_instances
                WHERE definition_id = 'purchase-approval'
                  AND definition_snapshot_json IS NOT NULL
                """;

            var rows = new List<(string Id, string Json)>();
            using (var reader = select.ExecuteReader())
            {
                while (reader.Read())
                    rows.Add((reader.GetString(0), reader.GetString(1)));
            }

            foreach (var (id, snapshotJson) in rows)
            {
                var snapshot = JsonNode.Parse(snapshotJson) as JsonObject;
                if (snapshot == null)
                    continue;
                snapshot["rootNode"] = root.DeepClone();
                using var update = connection.CreateCommand();
                update.Transaction = transaction;
                update.CommandText = """
                    UPDATE "Workflow".workflow_instances
                    SET definition_snapshot_json = @json
                    WHERE id = @id
                    """;
                var jsonParam = update.CreateParameter();
                jsonParam.ParameterName = "json";
                jsonParam.Value = snapshot.ToJsonString();
                update.Parameters.Add(jsonParam);
                var idParam = update.CreateParameter();
                idParam.ParameterName = "id";
                idParam.Value = id;
                update.Parameters.Add(idParam);
                update.ExecuteNonQuery();
            }
        });
    }

    public override void Down()
    {
    }

    private static string ReadJson()
    {
        var assembly = typeof(PurchaseWorkflowConditions).Assembly;
        var name = assembly.GetManifestResourceNames().Single(item => item.EndsWith("purchase-approval.json", StringComparison.Ordinal));
        using var stream = assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException("purchase-approval.json is missing from the assembly.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().Trim().TrimStart('\uFEFF');
    }
}
