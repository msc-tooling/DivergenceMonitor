using System.Diagnostics;

public class GitMonitor
{
    private readonly string _repoPath;
    private const int WarningThreshold = 500; // lines
    private const int DangerThreshold = 1000; // lines

    public GitMonitor(string repoPath)
    {
        _repoPath = repoPath;
        if (!Directory.Exists(Path.Combine(repoPath, ".git")))
            throw new ArgumentException("Not a git repository");
    }

    public GitStats GetStats()
    {
        var stats = new GitStats();

        // Get untracked files
        stats.UntrackedFiles = GetUntrackedFiles();
        stats.UntrackedDiffSize = GetUntrackedDiffSize(stats.UntrackedFiles);

        // Get staged changes
        stats.StagedDiffSize = GetDiffSize("--cached");

        // Get unstaged changes (tracked files)
        stats.UnstagedDiffSize = GetDiffSize("");

        // Get modified files with their individual diff sizes
        stats.ModifiedFiles = GetModifiedFilesWithDiffs();

        return stats;
    }

    private List<string> GetUntrackedFiles()
    {
        var output = RunGitCommand("ls-files --others --exclude-standard");
        return output.Split('\n', StringSplitOptions.RemoveEmptyEntries).ToList();
    }

    private int GetUntrackedDiffSize(List<string> files)
    {
        int total = 0;
        foreach (var file in files)
        {
            // Skip IDE and build artifacts
            if (ShouldSkipFile(file))
                continue;

            var path = Path.Combine(_repoPath, file);
            if (File.Exists(path))
            {
                try
                {
                    total += File.ReadAllLines(path).Length;
                }
                catch (IOException)
                {
                    // File locked or inaccessible, skip it
                    Console.WriteLine($"Skipping locked file: {file}");
                }
                catch (UnauthorizedAccessException)
                {
                    // No access, skip it
                }
            }
        }
        return total;
    }

    private bool ShouldSkipFile(string file)
    {
        var lowerFile = file.ToLower();

        // Skip Visual Studio files
        if (lowerFile.Contains(".vs/") || lowerFile.Contains(".vs\\"))
            return true;

        // Skip other common IDE/build artifacts
        if (lowerFile.Contains("bin/") || lowerFile.Contains("bin\\"))
            return true;
        if (lowerFile.Contains("obj/") || lowerFile.Contains("obj\\"))
            return true;
        if (lowerFile.EndsWith(".user"))
            return true;
        if (lowerFile.EndsWith(".suo"))
            return true;

        return false;
    }

    private int GetDiffSize(string args)
    {
        var output = RunGitCommand($"diff {args} --numstat");
        return ParseNumstat(output);
    }

    private Dictionary<string, int> GetModifiedFilesWithDiffs()
    {
        var result = new Dictionary<string, int>();

        // Staged files
        var staged = RunGitCommand("diff --cached --numstat");
        AddToDict(result, staged);

        // Unstaged files
        var unstaged = RunGitCommand("diff --numstat");
        AddToDict(result, unstaged);

        return result;
    }

    private void AddToDict(Dictionary<string, int> dict, string numstat)
    {
        var lines = numstat.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        foreach (var line in lines)
        {
            var parts = line.Split('\t');
            if (parts.Length >= 3)
            {
                var added = parts[0] == "-" ? 0 : int.Parse(parts[0]);
                var deleted = parts[1] == "-" ? 0 : int.Parse(parts[1]);
                var file = parts[2];
                var total = added + deleted;

                if (dict.ContainsKey(file))
                    dict[file] += total;
                else
                    dict[file] = total;
            }
        }
    }

    private int ParseNumstat(string output)
    {
        int total = 0;
        var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries);

        foreach (var line in lines)
        {
            var parts = line.Split('\t');
            if (parts.Length >= 2)
            {
                var added = parts[0] == "-" ? 0 : int.Parse(parts[0]);
                var deleted = parts[1] == "-" ? 0 : int.Parse(parts[1]);
                total += added + deleted;
            }
        }
        return total;
    }

    private string RunGitCommand(string args)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "git",
            Arguments = args,
            WorkingDirectory = _repoPath,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = Process.Start(psi);
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();

        return output;
    }

    public void PrintReport(GitStats stats)
    {
        Console.WriteLine("=== Git Change Monitor ===\n");

        if (stats.UntrackedFiles.Any())
        {
            Console.WriteLine($"📄 Untracked files: {stats.UntrackedFiles.Count}");
            Console.WriteLine($"   Lines in untracked: {stats.UntrackedDiffSize}");
        }

        Console.WriteLine($"📝 Staged changes: {stats.StagedDiffSize} lines");
        Console.WriteLine($"📝 Unstaged changes: {stats.UnstagedDiffSize} lines");
        Console.WriteLine($"📊 TOTAL changes: {stats.TotalDiffSize} lines\n");

        // Warning levels
        if (stats.TotalDiffSize > DangerThreshold)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"⚠️  DANGER: {stats.TotalDiffSize} lines is too large!");
            Console.WriteLine("   Consider breaking this into smaller commits.");
            Console.ResetColor();
        }
        else if (stats.TotalDiffSize > WarningThreshold)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"⚠️  WARNING: {stats.TotalDiffSize} lines is getting large.");
            Console.WriteLine("   Consider committing soon.");
            Console.ResetColor();
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("✓ Change size looks good!");
            Console.ResetColor();
        }

        // Show top modified files
        if (stats.ModifiedFiles.Any())
        {
            Console.WriteLine("\nTop modified files:");
            var top = stats.ModifiedFiles.OrderByDescending(x => x.Value).Take(5);
            foreach (var file in top)
            {
                Console.WriteLine($"  {file.Key}: {file.Value} lines");
            }
        }
    }
}