using System;
using System.Collections.Generic;
using Combat;
using Stats;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace WagonSystem
{
    // 한 마차의 병사 전부: 막사나 능력이 부르면 만들어 스탯을 걸고 진영에 넣으며, 시간이 끝나거나 쓰러지면 치우고 알린다
    public class RunnerArmy
    {
        private const int MAX_FIELD_UNITS = 60;       // 한 진영이 동시에 내보낼 수 있는 병사 수
        private const float SPAWN_SPREAD = 0.3f;      // 나오는 자리를 흩는 반경 (m)
        private const float GIANT_SIZE = 2.4f;        // 합쳐진 거대 병사의 크기 배율

        private readonly RunnerEscort prefab;
        private readonly WagonLayout layout;
        private readonly Wagon wagon;                        // 병사에게 피해·치명타 성장분을 주는 마차
        private readonly IReadOnlyList<Entity> hostiles;     // 상대 진영 전투원
        private readonly List<Entity> allies;                // 우리 진영 전투원, 살아 있는 병사를 넣고 뺀다

        private readonly List<RunnerEscort> alive = new List<RunnerEscort>();

        private const float AURA_INTERVAL = 0.5f;   // 공포 기운을 다시 거는 간격 (초)
        private float auraWait;
        private readonly List<EquipmentStat> stats = new List<EquipmentStat>();   // 병사 하나에 걸 스탯
        public FortressGate Gate { private get; set; }   // 지상군이 나올 문, 없으면 나올 자리에서 바로 걷는다
        public bool HasRoom => alive.Count < MAX_FIELD_UNITS;

        public event Action<Entity, DamageResult> OnUnitDamaged;   // 병사가 맞음
        public event Action<RunnerEscort> OnUnitSpawned;           // 병사가 나옴
        public event Action<RunnerEscort> OnUnitDied;              // 병사가 쓰러짐
        public event Action<PlacedPart, Vector3> OnUnitAttacked;   // 막사가 자기 병사로 공격함 (막사, 노린 자리)

        /// <summary>병사를 만들 프리팹과 두 진영을 받아 만든다.</summary>
        /// <param name="prefab">병사 프리팹</param>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="wagon">공격력을 줄 마차</param>
        /// <param name="hostiles">상대 진영 전투원</param>
        /// <param name="allies">우리 진영 전투원</param>
        public RunnerArmy(RunnerEscort prefab, WagonLayout layout, Wagon wagon, IReadOnlyList<Entity> hostiles, List<Entity> allies)
        {
            this.prefab = prefab;
            this.layout = layout;
            this.wagon = wagon;
            this.hostiles = hostiles;
            this.allies = allies;
        }

        /// <summary>자리가 남으면 병사 하나를 만들어 스탯을 걸고 진영에 넣는다.</summary>
        /// <param name="owner">내보낸 기물</param>
        /// <param name="piece">병사의 모습·공격을 가진 막사 기물</param>
        /// <param name="position">나올 자리</param>
        /// <param name="rotation">나올 방향</param>
        /// <param name="isMain">막사가 부대로 내보낸 병사인지</param>
        /// <param name="size">크기 배율</param>
        /// <param name="strength">공격력·체력 배율</param>
        /// <returns>만든 병사, 자리가 없으면 null</returns>
        public RunnerEscort Spawn(PlacedPart owner, BarracksPieceData piece, Vector3 position, Quaternion rotation, bool isMain, float size = 1f, float strength = 1f)
        {
            if (!HasRoom) return null;
            PartTraits traits = owner.Traits;
            Wagon hostile = FindHostileWagon();
            bool ambush = isMain && hostile != null && traits.Has(ETrait.Ambush);
            EUnitMove move = MoveOf(owner, piece);
            bool walks = move == EUnitMove.Ground;
            bool gated = walks && !ambush && Gate != null && IsAboard(position);
            if (ambush) position = walks ? hostile.GetGroundPoint(hostile.Position * 2f - wagon.Position) : hostile.GetBackTarget()?.Position ?? position;
            else if (gated) position = Gate.Inside;
            else if (walks) position.y = wagon.Position.y;
            Vector2 spread = Random.insideUnitCircle * SPAWN_SPREAD;
            Vector3 offset = gated ? Gate.transform.right * spread.x : new Vector3(spread.x, 0f, spread.y);   // 문에서는 폭 안에서만 흩는다
            RunnerEscort escort = Object.Instantiate(prefab, position + offset, rotation);
            if (walks) escort.SetGrounded(wagon.Position.y, gated ? Gate.Exit + offset : escort.transform.position);
            escort.SetLook(piece, size, move);
            escort.Init(owner, piece, hostiles, isMain, strength);
            escort.OwnerStatus = wagon.FindPart(owner)?.Status;
            CollectStats(escort);
            escort.Configure(stats);
            escort.Refill();
            escort.AddShield(escort.MaxHp * traits.Sum(ETrait.UnitShield));
            escort.OnDamaged += HandleDamaged;
            escort.OnAttacked += HandleAttacked;
            escort.OnPromoted += HandlePromoted;
            alive.Add(escort);
            allies.Add(escort);
            OnUnitSpawned?.Invoke(escort);
            return escort;
        }

        /// <summary>시간이 끝나거나 쓰러진 병사를 치우고, 많이 모인 병사를 하나로 합친다.</summary>
        public void Tick()
        {
            for (int i = alive.Count - 1; i >= 0; i--)
            {
                RunnerEscort escort = alive[i];
                if (escort != null && !escort.Expired) continue;
                alive.RemoveAt(i);
                bool died = escort != null && escort.IsDead;
                if (died) OnUnitDied?.Invoke(escort);
                Remove(escort);
            }
            foreach (PlacedPart part in layout.Placed) if (!part.IsBroken && part.Traits.Has(ETrait.Gather)) Gather(part);
            SpreadDread();
        }

        /// <summary>공포 기운을 가진 본 병사가 살아 있으면 간격마다 적 포탑·막사·병사에 공포를 다시 건다.</summary>
        private void SpreadDread()
        {
            auraWait -= Time.deltaTime;
            if (auraWait > 0f) return;
            auraWait = AURA_INTERVAL;
            RunnerEscort lord = alive.Find(escort => escort != null && !escort.Expired && escort.IsMain && escort.Part.Traits.Has(ETrait.DreadAura));
            if (lord == null) return;
            float keep = AURA_INTERVAL * 1.2f;
            foreach (Entity enemy in hostiles)
            {
                if (enemy is RunnerEscort foe && foe.IsTargetable) foe.Status.TryAdd(EStatus.Fear, 0d, lord.Part, keep);
                if (!(enemy is Wagon fort)) continue;
                foreach (RunnerPart body in fort.Parts)
                {
                    EWagonPartKind kind = body.Part.Data.Kind;
                    if (body.Hp > 0d && (kind == EWagonPartKind.Turret || kind == EWagonPartKind.Barracks)) body.Status.TryAdd(EStatus.Fear, 0d, lord.Part, keep);
                }
            }
        }

        /// <summary>그 막사의 병사가 다 모였으면 거대 병사 하나로 바꾼다.</summary>
        /// <param name="part">막사 기물</param>
        private void Gather(PlacedPart part)
        {
            int need = (int)part.Traits.Sum(ETrait.Gather);
            List<RunnerEscort> gathered = alive.FindAll(escort => escort != null && escort.Part == part && escort.IsMain);
            if (gathered.Count < need) return;
            Vector3 point = gathered[0].Position;
            Quaternion rotation = gathered[0].transform.rotation;
            for (int i = 0; i < need; i++)
            {
                alive.Remove(gathered[i]);
                Remove(gathered[i]);
            }
            Spawn(part, part.UnitPiece, new Vector3(point.x, wagon.Position.y, point.z), rotation, false, GIANT_SIZE, part.Traits.Limit(ETrait.Gather));
        }

        /// <summary>나가 있는 병사의 스탯을 다시 건다.</summary>
        public void RefreshStats()
        {
            foreach (RunnerEscort escort in alive) if (escort != null) RefreshStats(escort);
        }

        /// <summary>나가 있는 병사를 모두 한 대상으로 돌격시킨다.</summary>
        /// <param name="target">돌격할 대상, 없으면 하지 않는다</param>
        /// <param name="duration">돌격 시간 (초)</param>
        /// <param name="damageBonus">돌격 중 피해 증가</param>
        public void Rally(ITargetable target, float duration, double damageBonus)
        {
            if (target == null) return;
            foreach (RunnerEscort escort in alive) if (escort != null) escort.Rally(target, duration, damageBonus);
        }

        /// <summary>병사를 내보내지 않고 막사 병사의 스탯을 구한다.</summary>
        /// <param name="barracks">막사 기물</param>
        /// <returns>병사 하나의 스탯</returns>
        public StatContainer PreviewStats(PlacedPart barracks)
        {
            BarracksPieceData piece = barracks.UnitPiece;
            CollectStats(barracks, piece);
            return RunnerEscort.PreviewStats(piece, stats);
        }

        /// <summary>나가 있는 병사를 모두 치운다.</summary>
        public void Clear()
        {
            foreach (RunnerEscort escort in alive) Remove(escort);
            alive.Clear();
        }

        /// <summary>남은 적 마차를 찾는다.</summary>
        /// <returns>적 마차, 없으면 null</returns>
        private Wagon FindHostileWagon()
        {
            foreach (Entity enemy in hostiles) if (enemy is Wagon found && found.IsTargetable) return found;
            return null;
        }

        /// <summary>그 자리가 우리 요새 위인지 확인한다.</summary>
        /// <param name="position">자리</param>
        /// <returns>요새 위인지</returns>
        private bool IsAboard(Vector3 position)
        {
            Vector3 offset = position - wagon.Position;
            offset.y = 0f;
            return offset.magnitude <= wagon.BodyRadius;
        }

        /// <summary>병사 하나의 스탯을 다시 건다.</summary>
        /// <param name="escort">병사</param>
        private void RefreshStats(RunnerEscort escort)
        {
            CollectStats(escort);
            escort.Configure(stats);
        }

        /// <summary>병사가 걸어갈지 날아갈지 정한다: 막사가 부르면 그 막사의 이동, 다른 기물이 부르면 지상군이다.</summary>
        /// <param name="owner">부른 기물</param>
        /// <param name="piece">병사의 모습을 가진 막사 기물</param>
        /// <returns>병사의 이동</returns>
        public static EUnitMove MoveOf(PlacedPart owner, BarracksPieceData piece)
        {
            if (owner == null) return piece.UnitMove;
            if (owner.Data.Kind != EWagonPartKind.Barracks) return EUnitMove.Ground;
            return owner.UnitPiece != null ? owner.UnitPiece.UnitMove : piece.UnitMove;
        }

        /// <summary>막사 스탯에 병사마다 다른 배율(강화 병사·정예)을 더해 모은다.</summary>
        /// <param name="escort">병사</param>
        private void CollectStats(RunnerEscort escort)
        {
            CollectStats(escort.Part, escort.Piece);
            if (escort.Strength == 1d) return;
            stats.Add(new EquipmentStat(EStatType.Attack, EStatModType.PercentMult, escort.Strength - 1d));
            stats.Add(new EquipmentStat(EStatType.MaxHp, EStatModType.PercentMult, escort.Strength - 1d));
        }

        /// <summary>병사에 걸 막사 스탯·강화·규칙을 모은다.</summary>
        /// <param name="owner">내보낸 기물</param>
        /// <param name="piece">병사의 모습·공격을 가진 막사 기물</param>
        private void CollectStats(PlacedPart owner, BarracksPieceData piece)
        {
            stats.Clear();
            foreach (EquipmentStat stat in piece.Stats) stats.Add(stat);
            foreach (EStatType type in Wagon.GrowthStats) if (wagon.GetGrowth(type) != 0d) stats.Add(new EquipmentStat(type, EStatModType.Flat, wagon.GetGrowth(type)));   // 마차가 키운 피해·치명타는 포탑처럼 병사도 받는다
            double unitHp = owner.Traits.Sum(ETrait.UnitHp);
            if (unitHp != 0d) stats.Add(new EquipmentStat(EStatType.MaxHp, EStatModType.PercentAdd, unitHp));
            if (owner.Data.Kind == EWagonPartKind.Barracks)
            {
                layout.AppendBoostStats(owner, stats);
                layout.GetReceivedBonuses(owner, stats);
            }
        }

        /// <summary>병사가 맞았음을 알린다.</summary>
        /// <param name="unit">맞은 병사</param>
        /// <param name="result">받은 피해</param>
        private void HandleDamaged(Entity unit, DamageResult result)
        {
            OnUnitDamaged?.Invoke(unit, result);
        }

        /// <summary>막사가 부대로 내보낸 병사의 공격이면 알린다.</summary>
        /// <param name="escort">공격한 병사</param>
        /// <param name="point">노린 자리</param>
        private void HandleAttacked(RunnerEscort escort, Vector3 point)
        {
            if (escort.Piece == escort.Part.UnitPiece) OnUnitAttacked?.Invoke(escort.Part, point);
        }

        /// <summary>정예가 된 병사의 스탯을 다시 건다.</summary>
        /// <param name="escort">정예가 된 병사</param>
        private void HandlePromoted(RunnerEscort escort)
        {
            RefreshStats(escort);
            escort.Refill();
        }

        /// <summary>병사를 진영에서 빼고 치운다 (쓰러졌으면 떨어지는 연출).</summary>
        /// <param name="escort">치울 병사</param>
        private void Remove(RunnerEscort escort)
        {
            allies.Remove(escort);
            if (escort == null) return;
            escort.OnDamaged -= HandleDamaged;
            escort.OnAttacked -= HandleAttacked;
            escort.OnPromoted -= HandlePromoted;
            if (escort.IsDead) escort.Fall();
            else Object.Destroy(escort.gameObject);
        }
    }
}
