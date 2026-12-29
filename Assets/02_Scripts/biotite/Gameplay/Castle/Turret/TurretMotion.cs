using System.Collections.Generic;
using UnityEngine;

namespace CastleSystem
{
    // 포탑 모형의 발사 동작, 쏠 때마다 나뉜 부위를 움직이고 연발이면 발마다 다시 움직인다 (복셀 굽기가 붙인다)
    public class TurretMotion : MonoBehaviour
    {
        [SerializeField] private List<PartMove> moves = new List<PartMove>();

        private float interval;   // 공격 간격 (초)

        private int shotsLeft;    // 연발로 남은 발 수
        private float shotGap;
        private float shotWait;

        /// <summary>움직일 부위 목록을 정한다.</summary>
        /// <param name="partMoves">부위별 동작</param>
        public void SetMoves(List<PartMove> partMoves)
        {
            moves = partMoves;
        }

        /// <summary>한 번 쏜 동작을 시작한다.</summary>
        /// <param name="shots">이어 나가는 발 수</param>
        /// <param name="gap">발 사이 간격 (초)</param>
        /// <param name="attackRate">초당 공격 횟수</param>
        public void Play(int shots, float gap, float attackRate)
        {
            interval = attackRate > 0f ? 1f / attackRate : 1f;
            shotsLeft = shots - 1;
            shotGap = gap;
            shotWait = gap;
            Kick();
        }

        /// <summary>부위마다 제자리를 기억시킨다.</summary>
        private void Awake()
        {
            foreach (PartMove move in moves) move.Init();
        }

        /// <summary>머리가 적을 향해 돈 뒤에 남은 연발과 부위를 움직인다.</summary>
        private void LateUpdate()
        {
            if (shotsLeft > 0)
            {
                shotWait -= Time.deltaTime;
                if (shotWait <= 0f)
                {
                    shotsLeft--;
                    shotWait += shotGap;
                    Kick();
                }
            }
            foreach (PartMove move in moves) move.Tick(Time.deltaTime);
        }

        /// <summary>모든 부위의 동작을 시작한다.</summary>
        private void Kick()
        {
            foreach (PartMove move in moves) move.Kick(interval);
        }
    }
}
