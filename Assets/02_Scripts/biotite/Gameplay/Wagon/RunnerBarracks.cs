using System;
using DG.Tweening;
using UnityEngine;

namespace WagonSystem
{
    // 막사 기물 하나, 싸우는 중이면 쿨타임마다(능력이 부르면 바로) 부대를 불러 병사를 하나씩 줄지어 내보낸다
    public class RunnerBarracks : MonoBehaviour
    {
        private const float SPAWN_PUNCH = 0.15f;      // 병사가 나올 때 막사가 들썩이는 비율
        private const float SPAWN_DURATION = 0.3f;    // 들썩이는 시간 (초)

        private const float SPAWN_INTERVAL = 0.12f;   // 부대 안에서 병사가 나오는 간격 (초)
        private const int MAX_PENDING = 30;           // 밀려 있을 수 있는 병사 수
        private int pending;       // 아직 안 나온 병사 수
        private float spawnWait;   // 다음 병사까지 남은 시간 (초)

        private PlacedPart part;
        private RunnerArmy army;   // 병사를 만들고 치우는 부대

        private bool active;
        private float cooldown;

        public event Action<PlacedPart, Vector3> OnSquadCalled;   // 부대를 부름 (막사, 자리)

        /// <summary>막사 기물과 병사를 맡길 부대를 받는다.</summary>
        /// <param name="placedPart">막사 기물</param>
        /// <param name="wagonArmy">마차의 병사 전부</param>
        public void Init(PlacedPart placedPart, RunnerArmy wagonArmy)
        {
            part = placedPart;
            army = wagonArmy;
        }

        /// <summary>부대를 부를지 정한다 (나가 있는 병사는 그대로 둔다).</summary>
        /// <param name="on">부를지</param>
        public void SetActive(bool on)
        {
            active = on;
            cooldown = 0f;
            pending = 0;
        }

        /// <summary>막사를 들썩이며 레벨과 능력에 맞는 병사 수만큼 새 부대를 부른다.</summary>
        public void CallSquad()
        {
            if (!active) return;
            pending = Mathf.Min(MAX_PENDING, pending + part.UnitPiece.SquadSize(part.EffectiveLevel) + part.SquadBonus);
            Transform building = transform.parent;
            building.DOKill(true);
            building.DOPunchScale(Vector3.one * SPAWN_PUNCH, SPAWN_DURATION, 6, 0.6f).SetLink(building.gameObject);
            OnSquadCalled?.Invoke(part, transform.position);
        }

        /// <summary>다음 부대까지 남은 시간을 줄인다.</summary>
        /// <param name="seconds">줄일 시간 (초)</param>
        public void Hasten(float seconds)
        {
            cooldown -= seconds;
        }

        /// <summary>싸우는 중이면 쿨타임마다 부대를 불러 진영에 자리가 남는 만큼 하나씩 내보낸다.</summary>
        private void Update()
        {
            if (!active) return;
            cooldown -= Time.deltaTime * part.Status.SpeedRate;
            if (cooldown <= 0f)
            {
                cooldown = part.UnitPiece.UnitCooldown;
                CallSquad();
            }
            spawnWait -= Time.deltaTime;
            if (pending == 0 || spawnWait > 0f || !army.HasRoom) return;
            spawnWait = SPAWN_INTERVAL;
            pending--;
            army.Spawn(part, part.UnitPiece, transform.position, transform.rotation, true);
        }
    }
}
