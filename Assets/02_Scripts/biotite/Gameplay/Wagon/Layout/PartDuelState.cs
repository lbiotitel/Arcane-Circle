namespace WagonSystem
{
    // 놓인 기물 하나의 대결 중 상태
    public class PartDuelState
    {
        public bool IsBroken { get; internal set; }                 // 부서졌는지, 부서지면 공격·소환·규칙이 멈춘다
        public StatusHolder Status { get; } = new StatusHolder();   // 걸린 상태이상

        public int SquadBonus { get; internal set; }   // 부대마다 더 나오는 병사 수
        public double Gold { get; internal set; }      // 능력으로 번 골드

        /// <summary>이번 대결에만 쓰는 값을 비운다 (부서진 표시는 판이 끝날 때 지운다).</summary>
        public void Clear()
        {
            Status.Clear();
            SquadBonus = 0;
            Gold = 0d;
        }
    }
}
