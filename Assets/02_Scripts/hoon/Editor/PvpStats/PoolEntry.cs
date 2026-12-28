namespace PvpStats
{
    // 묶음 폴더 하나와 그 정보·끝낸 런 수
    public class PoolEntry
    {
        public string Folder { get; }
        public BatchInfo Info { get; }   // 정보 파일이 없으면 null
        public int RunsDone { get; }
        public string Hash => Info != null ? Info.BalanceHash ?? "" : "";
        public string Name => System.IO.Path.GetFileName(Folder);

        /// <summary>묶음 하나를 담는다.</summary>
        /// <param name="folder">묶음 폴더</param>
        /// <param name="info">묶음 정보</param>
        /// <param name="runsDone">끝낸 런 수</param>
        public PoolEntry(string folder, BatchInfo info, int runsDone)
        {
            Folder = folder;
            Info = info;
            RunsDone = runsDone;
        }
    }
}
