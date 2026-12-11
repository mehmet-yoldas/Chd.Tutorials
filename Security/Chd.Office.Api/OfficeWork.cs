public record WorkItem(int Id, string Title, string Detail);

public record WorkBody(string? Title, string? Detail);

public static class OfficeWork
{
    private static readonly Lock Gate = new();
    private static int _next = 9;
    private static readonly Dictionary<string, List<WorkItem>> Pages = new()
    {
        ["orders"] =
        [
            new(1, "Desk lamps", "120"),
            new(2, "Paper", "40"),
        ],
        ["payroll"] =
        [
            new(3, "March salaries", "2400"),
            new(4, "April salaries", "2400"),
        ],
        ["supplies"] =
        [
            new(5, "Toner", "6"),
            new(6, "Notebooks", "24"),
        ],
        ["notices"] =
        [
            new(7, "Friday meeting", "10:00"),
            new(8, "Door code", "4412"),
        ],
    };

    public static WorkItem[] List(string page) => Snapshot(Pages[page]);

    public static WorkItem Add(string page, WorkBody body) => Add(Pages[page], body);

    public static WorkItem? Save(string page, int id, WorkBody body) => Save(Pages[page], id, body);

    public static bool Delete(string page, int id) => Delete(Pages[page], id);

    private static WorkItem[] Snapshot(List<WorkItem> items)
    {
        lock (Gate)
            return items.ToArray();
    }

    private static WorkItem Add(List<WorkItem> items, WorkBody body)
    {
        lock (Gate)
        {
            var item = new WorkItem(_next++, Clean(body.Title), Clean(body.Detail));
            items.Add(item);
            return item;
        }
    }

    private static WorkItem? Save(List<WorkItem> items, int id, WorkBody body)
    {
        lock (Gate)
        {
            var index = items.FindIndex(item => item.Id == id);
            if (index < 0)
                return null;
            var item = new WorkItem(id, Clean(body.Title), Clean(body.Detail));
            items[index] = item;
            return item;
        }
    }

    private static bool Delete(List<WorkItem> items, int id)
    {
        lock (Gate)
            return items.RemoveAll(item => item.Id == id) > 0;
    }

    private static string Clean(string? value) => (value ?? "").Trim();
}
