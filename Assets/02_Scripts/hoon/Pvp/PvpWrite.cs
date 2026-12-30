using System;

namespace Pvp
{
    // 서버에 한 묶음으로 보낼 쓰기들과 성공하면 될 플레이어 문서 상태
    public class PvpWrite
    {
        public static readonly PvpWrite Failed = new PvpWrite(null);   // 만들 재료를 못 받아 다시 시도해야 함

        public string[] Writes { get; }
        public PlayerState Next { get; }
        public Action OnSent { get; set; }   // 서버에 들어간 뒤 할 일, 없으면 null

        /// <summary>다음 상태와 쓰기들로 만든다.</summary>
        /// <param name="next">성공하면 될 플레이어 문서 상태</param>
        /// <param name="writes">쓰기 JSON들</param>
        public PvpWrite(PlayerState next, params string[] writes)
        {
            Next = next;
            Writes = writes;
        }
    }
}
