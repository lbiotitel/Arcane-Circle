using System;
using System.Collections.Generic;
using Combat;
using DG.Tweening;
using Stats;
using UnityEngine;

namespace WagonSystem
{
    // 막사 부품 하나, 싸우는 중이면 쿨타임마다 막사 안에서 날개 달린 작은 병사 부대를 줄지어 내보내 상대 마차로 날아가게 하고, 시간이 끝나거나 쓰러진 병사를 치운다
    public class RunnerBarracks : MonoBehaviour
    {
        private const float SPAWN_PUNCH = 0.15f;      // 병사가 나올 때 막사가 들썩이는 비율
        private const float SPAWN_DURATION = 0.3f;    // 들썩이는 시간 (초)

        private const int MAX_FIELD_UNITS = 60;       // 한 진영이 동시에 내보낼 수 있는 병사 수
        private const float SPAWN_INTERVAL = 0.12f;   // 부대 안에서 병사가 나오는 간격 (초)
        private const float SPAWN_SPREAD = 0.3f;      // 막사 안에서 나오는 자리를 흩는 반경 (m)
        private int pending;       // 이번 부대에서 아직 안 나온 병사 수
        private float spawnWait;   // 다음 병사까지 남은 시간 (초)

        private RunnerEscort escortPrefab;
        private PlacedPart part;
        private BarracksCardData card;
        private IReadOnlyList<Entity> hostiles;   // 상대 진영 전투원
        private List<Entity> allies;              // 우리 진영 전투원, 살아 있는 병사를 넣고 뺀다
        private readonly List<RunnerEscort> alive = new List<RunnerEscort>();

        private readonly List<EquipmentStat> stats = new List<EquipmentStat>();
        private double unitAttack;   // 병사 하나의 기본 공격력
        private bool active;
        private float cooldown;

        public event Action<Entity, DamageResult> OnUnitDamaged;   // 내보낸 병사가 맞음

        /// <summary>막사 부품·병사 원본·노릴 상대·우리 진영 목록을 받는다.</summary>
        /// <param name="placedPart">막사 부품</param>
        /// <param name="prefab">병사 원본</param>
        /// <param name="targets">노릴 상대 전투원 목록</param>
        /// <param name="team">우리 진영 전투원 목록, 병사를 넣고 뺀다</param>
        public void Init(PlacedPart placedPart, RunnerEscort prefab, IReadOnlyList<Entity> targets, List<Entity> team)
        {
            part = placedPart;
            card = (BarracksCardData)placedPart.Data;
            escortPrefab = prefab;
            hostiles = targets;
            allies = team;
        }

        /// <summary>병사에 걸 공격력(레벨 1 부대가 나눠 가진다)과 스탯을 정하고 살아 있는 병사에 바로 건다.</summary>
        /// <param name="attack">마차 공격력</param>
        /// <param name="bonuses">막사 자기 스탯·이웃 보너스</param>
        public void Configure(double attack, IReadOnlyList<EquipmentStat> bonuses)
        {
            unitAttack = attack / card.UnitSquad;
            stats.Clear();
            stats.AddRange(bonuses);
            foreach (RunnerEscort escort in alive) escort.Configure(unitAttack, stats);
        }

        /// <summary>지금 내보낼 병사의 스탯을 미리 계산한다 (툴팁용).</summary>
        /// <returns>병사 스탯</returns>
        public StatContainer PreviewUnitStats()
        {
            return RunnerEscort.PreviewStats(unitAttack, stats);
        }

        /// <summary>싸울지 정한다. 멈추면 병사를 모두 치운다.</summary>
        /// <param name="on">싸울지</param>
        public void SetActive(bool on)
        {
            active = on;
            cooldown = 0f;
            pending = 0;
            if (!on) ClearAll();
        }

        /// <summary>막사가 부서지면 소환만 멈춘다 (나가 있는 병사는 계속 싸운다).</summary>
        public void StopSpawning()
        {
            active = false;
        }

        /// <summary>시간이 끝난 병사는 치우고 쓰러진 병사는 떨어뜨리며, 싸우는 중이면 쿨타임마다 부대를 불러 진영에 자리가 남는 만큼 하나씩 내보낸다.</summary>
        private void Update()
        {
            for (int i = alive.Count - 1; i >= 0; i--)
            {
                if (alive[i] != null && !alive[i].Expired) continue;
                Remove(alive[i]);
                alive.RemoveAt(i);
            }
            if (!active) return;
            cooldown -= Time.deltaTime;
            if (cooldown <= 0f) CallSquad();
            spawnWait -= Time.deltaTime;
            if (pending == 0 || spawnWait > 0f || allies.Count > MAX_FIELD_UNITS) return;   // 진영 목록에는 마차 하나가 더 있다
            spawnWait = SPAWN_INTERVAL;
            pending--;
            Spawn();
        }

        /// <summary>막사를 들썩이며 레벨에 맞는 병사 수만큼 새 부대를 부른다.</summary>
        private void CallSquad()
        {
            cooldown = card.UnitCooldown;
            pending = card.SquadSize(part.Level);
            Transform building = transform.parent;
            building.DOKill(true);
            building.DOPunchScale(Vector3.one * SPAWN_PUNCH, SPAWN_DURATION, 6, 0.6f).SetLink(building.gameObject);
        }

        /// <summary>구독할 것 없이 병사만 치운다.</summary>
        private void OnDestroy()
        {
            ClearAll();
        }

        /// <summary>막사 안 흩어진 자리에서 병사 하나를 만들어 스탯을 걸고 체력을 채운 뒤 우리 진영에 넣는다.</summary>
        private void Spawn()
        {
            Vector2 spread = UnityEngine.Random.insideUnitCircle * SPAWN_SPREAD;
            RunnerEscort escort = Instantiate(escortPrefab, transform.position + new Vector3(spread.x, 0f, spread.y), transform.rotation);
            escort.SetLook(card.UnitAnimator, card.Faction);
            escort.Init(part, card.UnitAttack, hostiles, card.UnitRange, card.UnitLifetime);
            escort.Configure(unitAttack, stats);
            escort.Refill();
            escort.OnDamaged += HandleUnitDamaged;
            alive.Add(escort);
            allies.Add(escort);
        }

        /// <summary>병사가 맞았음을 알린다.</summary>
        /// <param name="unit">맞은 병사</param>
        /// <param name="result">받은 피해</param>
        private void HandleUnitDamaged(Entity unit, DamageResult result)
        {
            OnUnitDamaged?.Invoke(unit, result);
        }

        /// <summary>병사를 우리 진영에서 빼고, 쓰러졌으면 떨어뜨리고 아니면 바로 없앤다.</summary>
        /// <param name="escort">없앨 병사, 이미 없어졌으면 null</param>
        private void Remove(RunnerEscort escort)
        {
            allies.Remove(escort);
            if (escort == null) return;
            escort.OnDamaged -= HandleUnitDamaged;
            if (escort.IsDead) escort.Fall();
            else Destroy(escort.gameObject);
        }

        /// <summary>살아 있는 병사를 모두 없앤다.</summary>
        private void ClearAll()
        {
            foreach (RunnerEscort escort in alive) Remove(escort);
            alive.Clear();
        }
    }
}
