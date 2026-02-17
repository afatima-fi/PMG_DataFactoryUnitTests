namespace UnitTestsUsingAZDFTestFrameWrk.Classes
{
    internal class CopyActivityExecutionResultBase
    {
        public List<Dictionary<string, object>>? CopiedData { get; set; }
        public TimeSpan Duration { get; set; }
        public DateTime EndTime { get; set; }
        public string? ErrorMessage { get; set; }
        public int RowsCopied { get; set; }
        public int RowsRead { get; set; }
        public DateTime StartTime { get; set; }
        public bool Success { get; set; }
    }
}