public class GitStats
{
    public List<string> UntrackedFiles { get; set; } = new();
    public int UntrackedDiffSize { get; set; }
    public int StagedDiffSize { get; set; }
    public int UnstagedDiffSize { get; set; }
    public int TotalDiffSize => UntrackedDiffSize + StagedDiffSize + UnstagedDiffSize;
    public Dictionary<string, int> ModifiedFiles { get; set; } = new();
}
