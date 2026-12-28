namespace ChdRoslynMediator.Demo.Behaviors;

// The benchmark turns the pipeline output off so the timing only measures dispatch.
public static class DemoOutput
{
    public static bool Enabled { get; set; } = true;

    public static void WriteLine(string message)
    {
        if (Enabled)
            Console.WriteLine(message);
    }
}
