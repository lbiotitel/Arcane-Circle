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
    public class UnitArmy
    {
        private const int MAX_FIELD_UNITS = 60;       // 한 진영이 동시에 내보낼 수 있는 병사 수
        private const float SPAWN_SPREAD = 0.3f;      // 나오는 자리를 흩는 반경 (m)
        private const float GIANT_SIZE = 2.4f;        // 합쳐진 거대 병사의 크기 배율

        private readonly Unit prefab;
        private readonly Wagon wagon;                        // 병사에게 피해·치명타 성장분을 주는 마차
        private readonly List<Entity> hostiles;              // 상대 진영 전투원, 매혹된 병사가 잠깐 들어간다
        private readonly List<Entity> allies;                // 우리 진영 전투원, 살아 있는 병사를 넣고 뺀다
        private readonly EffectBank effectBank;               // 내보낸 기물의 효과를 꺼낼 은행
        private readonly DuelEventQueue duelEventQueue;                  // 병사가 나오고 쓰러진 것을 알릴 사건 줄

        private readonly List<Unit> alive = new List<Unit>();

        private readonly List<StatModifier> stats = new List<StatModifier>();   // 병사 하나에 걸 스탯
        public FortressGate Gate { private get; set; }   // 지상군이 나올 문, 없으면 나올 자리에서 바로 걷는다
        public IReadOnlyList<Unit> Alive => alive;   // 나가 있는 병사 (이번 프레임에 쓰러진 것도 들 수 있다)
        public bool HasRoom => alive.Count < MAX_FIELD_UNITS;

        public event Action<Entity, DamageResult> OnUnitDamaged;   // 병사가 맞음

        #region 병사 내보내기

        /// <summary>병사를 만들 프리팹과 두 진영을 받아 만든다.</summary>
        /// <param name="prefab">병사 프리팹</param>
        /// <param name="wagon">공격력을 줄 마차</param>
        /// <param name="hostiles">상대 진영 전투원</param>
        /// <param name="allies">우리 진영 전투원</param>
        /// <param name="effectBank">효과 은행</param>
        /// <param name="duelEventQueue">대결의 사건 줄</param>
        public UnitArmy(Unit prefab, Wagon wagon, List<Entity> hostiles, List<Entity> allies, EffectBank effectBank, DuelEventQueue duelEventQueue)
        {
            this.prefab = prefab;
            this.wagon = wagon;
            this.hostiles = hostiles;
            this.allies = allies;
            this.effectBank = effectBank;
            this.duelEventQueue = duelEventQueue;
        }

        /// <summary>자리가 남으면 병사 하나를 만들어 스탯을 걸고 진영에 넣는다.</summary>
        /// <param name="owner">내보낸 기물</param>
        /// <param name="piece">병사의 모습·공격을 가진 막사 기물</param>
        /// <param name="bonuses">막사가 병사에게 주는 보너스, 없으면 null</param>
        /// <param name="position">나올 자리</param>
        /// <param name="rotation">나올 방향</param>
        /// <param name="isMain">막사가 부대로 내보낸 병사인지</param>
        /// <param name="size">크기 배율</param>
        /// <param name="strength">공격력·체력 배율</param>
        /// <returns>만든 병사, 자리가 없으면 null</returns>
        public Unit Spawn(PlacedPart owner, BarracksPieceData piece, StatContainer bonuses, Vector3 position, Quaternion rotation, bool isMain, float size = 1f, float strength = 1f)
        {
            if (!HasRoom) return null;
            Wagon hostile = Wagon.FindAlive(hostiles);
            EffectAccount account = effectBank.Of(owner);
            EUnitMove move = MoveOf(account, piece);
            bool isWalker = move == EUnitMove.Ground;
            bool isAmbush = isMain && hostile != null && account.Get(EStatType.SpawnsBehind) > 0d;
            bool isGated = isWalker && !isAmbush && Gate != null && IsAboard(position);
            position = PickSpawnPoint(position, hostile, isWalker, isAmbush, isGated);
            Vector3 offset = PickSpread(isGated);
            Unit unit = Object.Instantiate(prefab, position + offset, rotation);
            UnitMover mover = isWalker
                ? CreateGroundMover(unit.transform, hostile, isGated ? Gate.Exit + offset : unit.transform.position)
                : new AirMover(unit.transform, wagon.Position.y, hostile != null ? hostile.DeckHeight : position.y);
            unit.SetMover(mover);
            unit.GetComponent<UnitVisual>().SetLook(piece, size, move);
            unit.Init(wagon, wagon.Side, owner, piece, bonuses, hostiles, isMain, strength, effectBank, duelEventQueue);
            unit.OwnerBody = wagon.Lineup.Find(owner);
            ApplyStartStats(unit);
            Join(unit);
            return unit;
        }

        /// <summary>나올 자리를 정한다: 기습이면 상대 뒤, 문이 있으면 문 안, 걷는 병사는 땅 높이.</summary>
        /// <param name="position">막사가 정한 자리</param>
        /// <param name="hostile">상대 요새, 없으면 null</param>
        /// <param name="isWalker">걷는 병사인지</param>
        /// <param name="isAmbush">상대 뒤에서 나오는지</param>
        /// <param name="isGated">우리 요새 문으로 나오는지</param>
        /// <returns>나올 자리</returns>
        private Vector3 PickSpawnPoint(Vector3 position, Wagon hostile, bool isWalker, bool isAmbush, bool isGated)
        {
            if (isAmbush) return isWalker ? hostile.GetGroundPoint(hostile.Position * 2f - wagon.Position) : hostile.GetBackTarget()?.Position ?? position;
            if (isGated) return Gate.Inside;
            if (isWalker) position.y = wagon.Position.y;
            return position;
        }

        /// <summary>병사끼리 겹치지 않게 흩을 거리를 정한다 (문에서는 문 폭 안에서만 흩는다).</summary>
        /// <param name="isGated">문으로 나오는지</param>
        /// <returns>나올 자리에 더할 거리</returns>
        private Vector3 PickSpread(bool isGated)
        {
            Vector2 spread = Random.insideUnitCircle * SPAWN_SPREAD;
            return isGated ? Gate.transform.right * spread.x : new Vector3(spread.x, 0f, spread.y);
        }

        /// <summary>막사·마차 보너스를 모은 스탯을 걸고 체력을 채운 뒤 보호막 비율만큼 최대 보호막을 준다.</summary>
        /// <param name="unit">새 병사</param>
        private void ApplyStartStats(Unit unit)
        {
            CollectStats(unit);
            unit.Configure(stats);
            unit.Refill();
            unit.Stats.AddModifier(new StatModifier(EStatType.MaxShield, EStatModType.Flat, unit.MaxHp * unit.Stats.GetValue(EStatType.ShieldRate)), this);
        }

        /// <summary>병사가 맞고 강화되는 것을 듣고 진영에 넣은 뒤 나왔다고 알린다.</summary>
        /// <param name="unit">새 병사</param>
        private void Join(Unit unit)
        {
            unit.OnDamaged += HandleDamaged;
            unit.OnBoosted += RefreshStats;
            unit.OnSideChanged += HandleSideChanged;
            alive.Add(unit);
            allies.Add(unit);
            duelEventQueue.Enqueue(new DuelEvent(ETrigger.UnitSpawned, wagon.Side, unit.Part, unit.Position, unit, unit: unit));
        }

        /// <summary>상대 요새의 가까운 옆면으로 걸어갈 지상군의 이동을 만든다.</summary>
        /// <param name="body">움직일 몸</param>
        /// <param name="hostile">상대 요새, 없으면 null</param>
        /// <param name="exit">문을 나와 처음 설 자리</param>
        /// <returns>지상군의 이동</returns>
        private GroundMover CreateGroundMover(Transform body, Wagon hostile, Vector3 exit)
        {
            float sideX = hostile != null ? hostile.GetGroundPoint(body.position).x : body.position.x;
            return new GroundMover(body, wagon.Position.y, exit, sideX);
        }

        #endregion

        #region 부대 돌보기

        /// <summary>시간이 끝나거나 쓰러진 병사를 치우고, 많이 모인 병사를 하나로 합친다.</summary>
        public void Tick()
        {
            for (int i = alive.Count - 1; i >= 0; i--)
            {
                Unit unit = alive[i];
                if (unit != null && !unit.IsExpired) continue;
                alive.RemoveAt(i);
                bool isDead = unit != null && unit.IsDead;
                if (isDead) duelEventQueue.Enqueue(new DuelEvent(ETrigger.UnitDied, wagon.Side, unit.Part, unit.Position, unit));
                Remove(unit);
            }
        }

        /// <summary>그 막사가 부대로 내보내 살아 있는 병사를 센다.</summary>
        /// <param name="part">막사 기물</param>
        /// <returns>병사 수</returns>
        public int CountMain(PlacedPart part)
        {
            int count = 0;
            foreach (Unit unit in alive) if (IsMainOf(unit, part)) count++;
            return count;
        }

        /// <summary>그 막사가 부대로 내보낸 병사를 모두 거대 병사 하나로 합친다.</summary>
        /// <param name="part">막사 기물</param>
        /// <param name="strength">합친 병사의 공격력·체력 배율</param>
        public void Merge(PlacedPart part, float strength)
        {
            List<Unit> gathered = alive.FindAll(unit => IsMainOf(unit, part));
            if (gathered.Count == 0) return;
            Vector3 point = gathered[0].Position;
            Quaternion rotation = gathered[0].transform.rotation;
            StatContainer bonuses = gathered[0].BonusStats;
            foreach (Unit unit in gathered)
            {
                alive.Remove(unit);
                Remove(unit);
            }
            Spawn(part, effectBank.Of(part).UnitPiece, bonuses, new Vector3(point.x, wagon.Position.y, point.z), rotation, false, GIANT_SIZE, strength);
        }

        /// <summary>살아 있는 병사를 상대 뒤로 순간이동시킨다.</summary>
        /// <param name="unit">옮길 병사</param>
        public void Leap(Unit unit)
        {
            Wagon hostile = Wagon.FindAlive(hostiles);
            if (unit == null || unit.IsExpired || unit.IsTurned || hostile == null) return;
            Vector3 position = PickSpawnPoint(unit.Position, hostile, unit.IsWalker, true, false) + PickSpread(false);
            unit.Leap(position, hostile.GetGroundPoint(position).x);
        }

        /// <summary>그 막사가 부대로 내보내 아직 싸우는 병사인지 확인한다.</summary>
        /// <param name="unit">병사</param>
        /// <param name="part">막사 기물</param>
        /// <returns>맞는지</returns>
        private static bool IsMainOf(Unit unit, PlacedPart part)
        {
            return unit != null && !unit.IsExpired && unit.Part == part && unit.IsMain;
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

        /// <summary>병사가 걸어갈지 날아갈지 정한다: 막사가 부르면 그 막사의 이동, 다른 기물이 부르면 지상군이다.</summary>
        /// <param name="owner">부른 기물의 효과 통장</param>
        /// <param name="piece">병사의 모습을 가진 막사 기물</param>
        /// <returns>병사의 이동</returns>
        public static EUnitMove MoveOf(EffectAccount owner, BarracksPieceData piece)
        {
            if (owner == null) return piece.UnitMove;
            if (owner.Part.Data.Kind != EWagonPartKind.Barracks) return EUnitMove.Ground;
            return owner.UnitPiece != null ? owner.UnitPiece.UnitMove : piece.UnitMove;
        }

        #endregion

        #region 스탯

        /// <summary>나가 있는 병사의 스탯을 다시 건다.</summary>
        public void RefreshStats()
        {
            foreach (Unit unit in alive) if (unit != null) RefreshStats(unit);
        }

        /// <summary>병사 하나의 스탯을 다시 건다.</summary>
        /// <param name="unit">병사</param>
        private void RefreshStats(Unit unit)
        {
            CollectStats(unit);
            unit.Configure(stats);
        }

        /// <summary>병사를 내보내지 않고 막사 병사의 스탯을 구한다.</summary>
        /// <param name="barracks">막사 기물</param>
        /// <param name="bonuses">막사가 병사에게 주는 보너스</param>
        /// <returns>병사 하나의 스탯</returns>
        public StatContainer PreviewStats(PlacedPart barracks, StatContainer bonuses)
        {
            BarracksPieceData piece = effectBank.Of(barracks).UnitPiece;
            CollectStats(piece, bonuses);
            return Unit.PreviewStats(piece, stats);
        }

        /// <summary>막사 스탯에 병사마다 다른 배율(강화 병사·정예)을 더해 모은다.</summary>
        /// <param name="unit">병사</param>
        private void CollectStats(Unit unit)
        {
            CollectStats(unit.Piece, unit.BonusStats);
            unit.Boosts.AppendTo(stats);
            if (unit.Strength == 1d) return;
            stats.Add(new StatModifier(EStatType.Attack, EStatModType.PercentMult, unit.Strength - 1d));
            stats.Add(new StatModifier(EStatType.MaxHp, EStatModType.PercentMult, unit.Strength - 1d));
        }

        /// <summary>병사에 걸 막사 자기 스탯·마차 성장분·막사가 준 보너스를 모은다.</summary>
        /// <param name="piece">병사의 모습·공격을 가진 막사 기물</param>
        /// <param name="bonuses">막사가 병사에게 주는 보너스, 없으면 null</param>
        private void CollectStats(BarracksPieceData piece, StatContainer bonuses)
        {
            stats.Clear();
            foreach (StatModifier stat in piece.Stats) stats.Add(stat);
            wagon.AppendGrowth(stats);   // 마차가 키운 피해·치명타는 포탑처럼 병사도 받는다
            bonuses?.CollectModifiers(stats);
        }

        #endregion

        #region 병사가 맞거나 사라질 때

        /// <summary>병사가 맞았음을 알린다.</summary>
        /// <param name="unit">맞은 병사</param>
        /// <param name="result">받은 피해</param>
        private void HandleDamaged(Entity unit, DamageResult result)
        {
            OnUnitDamaged?.Invoke(unit, result);
        }

        /// <summary>매혹되거나 풀린 병사를 새 진영으로 옮기고 그 편으로 싸우게 한다.</summary>
        /// <param name="unit">편이 바뀐 병사</param>
        private void HandleSideChanged(Unit unit)
        {
            Wagon hostile = Wagon.FindAlive(hostiles);
            List<Entity> from = unit.IsTurned ? allies : hostiles;
            List<Entity> to = unit.IsTurned ? hostiles : allies;
            if (hostile == null || !from.Remove(unit)) return;
            to.Add(unit);
            Wagon target = unit.IsTurned ? wagon : hostile;
            unit.Join(unit.IsTurned ? hostile : wagon, from, target.GetGroundPoint(unit.Position).x);
        }

        /// <summary>병사를 진영에서 빼고 치운다 (쓰러졌으면 떨어지는 연출).</summary>
        /// <param name="unit">치울 병사</param>
        private void Remove(Unit unit)
        {
            allies.Remove(unit);
            hostiles.Remove(unit);
            if (unit == null) return;
            unit.OnDamaged -= HandleDamaged;
            unit.OnBoosted -= RefreshStats;
            unit.OnSideChanged -= HandleSideChanged;
            if (unit.IsDead) unit.Fall();
            else Object.Destroy(unit.gameObject);
        }

        /// <summary>나가 있는 병사를 모두 치운다.</summary>
        public void Clear()
        {
            foreach (Unit unit in alive) Remove(unit);
            alive.Clear();
        }

        #endregion
    }
}
