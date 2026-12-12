using System.Collections.Generic;

namespace Maps
{
    // 보스를 잡아 클리어한 던전 기록, 던전이 열렸는지(선행 던전 클리어) 판단한다
    public class DungeonRecord
    {
        private readonly HashSet<string> cleared = new HashSet<string>();   // 클리어한 던전 id

        /// <summary>던전을 클리어했다고 기록한다.</summary>
        /// <param name="dungeon">클리어한 던전</param>
        public void MarkCleared(DungeonData dungeon)
        {
            if (dungeon != null) cleared.Add(dungeon.Id);
        }

        /// <summary>던전을 클리어했는지 검사한다.</summary>
        /// <param name="dungeon">검사할 던전</param>
        /// <returns>클리어했는지</returns>
        public bool IsCleared(DungeonData dungeon)
        {
            return dungeon != null && cleared.Contains(dungeon.Id);
        }

        /// <summary>선행 던전이 없거나 클리어했으면 열린 던전이다.</summary>
        /// <param name="dungeon">검사할 던전</param>
        /// <returns>갈 수 있는지</returns>
        public bool IsOpen(DungeonData dungeon)
        {
            return dungeon != null && (dungeon.RequiredDungeon == null || IsCleared(dungeon.RequiredDungeon));
        }
    }
}
