class Program
{
    static void Main(string[] args)
    {
        try
        {
            //var repoPath = args.Length > 0 ? args[0] : Directory.GetCurrentDirectory();
            var repoPath = args.Length > 0 ? args[0] : @"C:\Users\marti\Documents\code\DivergenceMonitor";
            Console.WriteLine("DivergenceCheck of: " + repoPath);
            var monitor = new GitMonitor(repoPath);
            var stats = monitor.GetStats();
            monitor.PrintReport(stats);

            // Example: Continuous monitoring
            if (args.Contains("--watch"))
            {
                Console.WriteLine("\nWatching for changes (Ctrl+C to exit)...\n");
                while (true)
                {
                    System.Threading.Thread.Sleep(5000);
                    Console.Clear();
                    stats = monitor.GetStats();
                    monitor.PrintReport(stats);
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
        }
    }
}
