using System;
using DG.Tweening;
using Stats;
using UnityEngine;

namespace WagonSystem
{
    // 막사 기물 하나, 능력이 부를 때마다 부대를 불러 병사를 하나씩 줄지어 내보낸다 (언제 부를지는 막사의 본 행동 능력이 정한다)
    public class RunnerBarracks : MonoBehaviour, IPartAction
    {
        private const float SPAWN_PUNCH = 0.15f;      // 병사가 나올 때 막사가 들썩이는 비율
        private const float SPAWN_DURATION = 0.3f;    // 들썩이는 시간 (초)

        private const float SPAWN_INTERVAL = 0.12f;   // 부대 안에서 병사가 나오는 간격 (초)
        private const int MAX_PENDING = 30;           // 밀려 있을 수 있는 병사 수
        private int pending;       // 아직 안 나온 병사 수
        private float spawnWait;   // 다음 병사까지 남은 시간 (초)

        private PlacedPart part;
        private RunnerArmy army;   // 병사를 만들고 치우는 부대
        private Wagon wagon;       // 행동력을 같이 쓰는 우리 마차

        private bool active;

        public event Action<PlacedPart, Vector3> OnSquadCalled;   // 부대를 부름 (막사, 자리)

        /// <summary>막사 기물과 병사를 맡길 부대, 행동력을 쓸 마차를 받는다.</summary>
        /// <param name="placedPart">막사 기물</param>
        /// <param name="wagonArmy">마차의 병사 전부</param>
        /// <param name="owner">우리 마차</param>
        public void Init(PlacedPart placedPart, RunnerArmy wagonArmy, Wagon owner)
        {
            part = placedPart;
            army = wagonArmy;
            wagon = owner;
        }

        /// <summary>부대를 부를지 정한다 (나가 있는 병사는 그대로 둔다).</summary>
        /// <param name="on">부를지</param>
        public void SetActive(bool on)
        {
            active = on;
            pending = 0;
        }

        /// <summary>싸우는 중이면 그 횟수만큼 바로 부대를 부른다.</summary>
        /// <param name="count">횟수</param>
        /// <param name="multiplier">쓰지 않음</param>
        /// <param name="wait">쓰지 않음</param>
        public void Activate(int count, double multiplier, float wait)
        {
            if (active) for (int i = 0; i < count; i++) CallSquad();
        }

        /// <summary>막사를 들썩이며 부대 수와 능력에 맞는 병사 수만큼 새 부대를 부른다.</summary>
        private void CallSquad()
        {
            pending = Mathf.Min(MAX_PENDING, pending + Mathf.Max(1, part.UnitPiece.SquadSize + part.SquadBonus + (int)part.Traits.Sum(ETrait.SquadSize)));
            Transform building = transform.parent;
            building.DOKill(true);
            building.DOPunchScale(Vector3.one * SPAWN_PUNCH, SPAWN_DURATION, 6, 0.6f).SetLink(building.gameObject);
            OnSquadCalled?.Invoke(part, transform.position);
        }

        /// <summary>싸우는 중이면 부른 병사를 진영에 자리가 남는 만큼 하나씩 내보낸다.</summary>
        private void Update()
        {
            if (!active || !part.UnitPiece.CallsSquads) return;
            spawnWait -= Time.deltaTime;
            if (pending == 0 || spawnWait > 0f || !army.HasRoom) return;
            spawnWait = SPAWN_INTERVAL;
            pending--;
            army.Spawn(part, part.UnitPiece, transform.position, transform.rotation, true);
        }

        /// <summary>부대를 준비하며 1초에 쓰는 행동력을 구한다.</summary>
        /// <returns>초당 행동력</returns>
        public double GetEnergyUse()
        {
            if (!part.UnitPiece.CallsSquads) return 0d;
            return part.UnitPiece.EnergyCost / part.UnitPiece.UnitCooldown * wagon.Stats.GetValue(EStatType.EnergyCost);
        }
    }
}
