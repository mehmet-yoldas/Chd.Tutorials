using Chd.Dispatch.Api.Models;

namespace Chd.Dispatch.Api.Services;

public static class DispatchInbox
{
    static readonly object Gate = new();
    static readonly List<ReceivedNote> Items = new();

    public static void Add(string bus, string call, string text)
    {
        lock (Gate)
        {
            Items.Insert(0, new ReceivedNote(bus, call, text, DateTimeOffset.Now));
            if (Items.Count > 50)
                Items.RemoveAt(Items.Count - 1);
        }
    }

    public static ReceivedNote[] All()
    {
        lock (Gate)
            return Items.ToArray();
    }
}
