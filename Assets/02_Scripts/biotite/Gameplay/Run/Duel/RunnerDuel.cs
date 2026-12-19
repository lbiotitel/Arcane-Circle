using System;
using System.Collections.Generic;
using Combat;
using Currencies;
using Items;
using DG.Tweening;
using Stats;
using UnityEngine;
using WagonSystem;

namespace RunSystem
{
    // 마차 대결 한 판: 두 진영의 전투원 목록을 들고, 매칭된 적 마차를 왼쪽에 세워 나란히 달리게 하고, 싸움을 켜고 끄며 맞은 연출을 띄우고 준 피해를 모은다
    public class RunnerDuel : MonoBehaviour
    {
        [SerializeField] private RunnerWagon enemyWagon;    // 적 마차 모형·포탑·막사
        [SerializeField] private Wagon enemyEntity;         // 적 마차 전투 개체
        public RunnerWagon EnemyWagon => enemyWagon;
        public Wagon EnemyEntity => enemyEntity;

        [SerializeField, Min(1f)] private float prepDistance = 16f;   // 적 마차가 나타나는 오른쪽 화면 밖 거리 (m)
        [SerializeField, Min(1f)] private float closeSpeed = 3f;       // 출발 뒤 옆 자리로 옮겨 가는 속도 (m/초)
        private Vector3 lane;   // 적 마차가 싸울 때 달리는 옆 자리
        public WagonLayout EnemyLayout { get; private set; }   // 이번 적 마차 조립 모델

        [SerializeField] private DamageTextSpawner damageText;   // 요새·기물·병사가 받은 피해 숫자
        [SerializeField] private DuelStormView storm;            // 두 요새가 닳을 때 덮치는 토네이도

        private const float WRECK_BEHIND = 35f;       // 부서진 마차가 뒤로 처지는 거리 (m)
        private const float WRECK_DURATION = 1.6f;    // 부서진 마차가 뒤로 처지는 시간 (초)

        private RunnerWagon playerWagon;
        private bool sharing;   // 이어진 상대 기물에 피해를 나눠 주는 중인지
        private Wagon playerEntity;
        private FactionData playerFaction;   // 종족 패시브
        private FactionData enemyFaction;
        private WagonData wagonData;   // 두 마차가 같이 쓰는 초기 스탯
        private RunMapData map;        // 옆 자리 간격·체력 배율
        private readonly object hpSource = new object();

        private readonly List<Entity> playerSide = new List<Entity>();
        private readonly List<Entity> enemySide = new List<Entity>();
        public List<Entity> PlayerSide => playerSide;   // 플레이어 마차와 살아 있는 병사
        public List<Entity> EnemySide => enemySide;     // 적 마차와 살아 있는 병사, 적이 없으면 빔

        public Vector3 Center => playerWagon.transform.position + Vector3.right * (map.LaneGap * 0.5f);   // 두 마차 가운데
        public float Width => map.LaneGap + playerWagon.ViewReach + enemyWagon.ViewReach;                 // 두 마차를 다리·바퀴까지 감싸는 폭 (m)

        public float EnemyHpRatio => (float)(enemyEntity.Hp / enemyEntity.MaxHp);   // 적 마차에 남은 체력 (0~1)

        private readonly DuelTally tally = new DuelTally();
        public DuelTally Tally => tally;   // 이번(준비 중이면 지난) 대결에서 우리 기물이 준 피해

        private readonly AbilityRunner abilities = new AbilityRunner();   // 두 마차의 기물 능력과 종족 패시브를 발동한다
        private DuelTeam playerTeam;
        private DuelTeam enemyTeam;
        private CurrencyContainer wallet;   // 능력이 골드를 얻거나 쓸 플레이어 지갑

        private const float GROWTH_START = 10f;       // 이 시간부터 양쪽이 받는 피해가 커진다 (초)
        private const double GROWTH_RATE = 0.05d;     // 그 뒤 1초마다 커지는 비율
        private const float WEAR_START = 45f;         // 이 시간부터 1초마다 두 요새가 함께 닳는다 (초)
        private const double WEAR_STEP = 0.02d;       // 닳을 때마다 더 커지는 비율 (최대 체력 기준)
        private int worn;        // 이번 대결에서 닳은 횟수
        private bool fighting;
        public bool IsFighting => fighting;
        public float Clock => abilities.Clock;   // 싸우기 시작하고 지난 시간 (초)

        public event Action OnEnemyWrecked;   // 적 마차 체력이 0이 됨
        public event Action<PlacedPart, PieceAbility> OnPartActed;   // 우리 기물이 발동함 (기물, 능력), 포탑 공격이나 부대 출전이면 능력은 null

        /// <summary>플레이어 마차와 공용 스탯·맵 규칙을 받아 진영을 만들고 적 마차를 치워 둔다.</summary>
        /// <param name="wagon">플레이어 마차 모형</param>
        /// <param name="entity">플레이어 마차 전투 개체</param>
        /// <param name="faction">플레이어 종족</param>
        /// <param name="data">마차 초기 스탯</param>
        /// <param name="rules">옆 자리 간격·체력 배율</param>
        /// <param name="road">적 마차 바퀴도 굴릴 배경</param>
        /// <param name="purse">플레이어 지갑</param>
        public void Init(RunnerWagon wagon, Wagon entity, FactionData faction, WagonData data, RunMapData rules, RunnerTreadmill road, CurrencyContainer purse)
        {
            wallet = purse;
            playerWagon = wagon;
            playerEntity = entity;
            playerFaction = faction;
            wagonData = data;
            map = rules;
            playerSide.Add(playerEntity);
            ScaleHp(playerEntity);
            playerEntity.OnDamaged += HandlePlayerDamaged;
            playerEntity.OnReflected += HandleReflected;
            enemyEntity.OnReflected += HandleReflected;
            enemyEntity.OnDamaged += HandleEnemyDamaged;
            enemyEntity.OnDied += HandleEnemyDied;
            enemyWagon.OnUnitDamaged += HandleEnemyUnitDamaged;
            playerWagon.OnUnitDamaged += HandlePlayerUnitDamaged;
            playerWagon.OnTriggered += HandlePlayerTriggered;
            abilities.OnFired += HandleAbilityFired;
            enemyWagon.OnTriggered += HandleEnemyTriggered;
            playerEntity.SetFrontSide(1f);
            enemyEntity.SetFrontSide(-1f);
            enemyWagon.Init(road);
            Clear();
        }

        /// <summary>구독을 푼다.</summary>
        private void OnDestroy()
        {
            if (playerEntity != null)
            {
                playerEntity.OnDamaged -= HandlePlayerDamaged;
                playerEntity.OnReflected -= HandleReflected;
            }
            if (playerWagon != null)
            {
                playerWagon.OnUnitDamaged -= HandlePlayerUnitDamaged;
                playerWagon.OnTriggered -= HandlePlayerTriggered;
            }
            if (enemyWagon != null)
            {
                enemyWagon.OnUnitDamaged -= HandleEnemyUnitDamaged;
                enemyWagon.OnTriggered -= HandleEnemyTriggered;
            }
            if (enemyEntity == null) return;
            enemyEntity.OnDamaged -= HandleEnemyDamaged;
            enemyEntity.OnReflected -= HandleReflected;
            enemyEntity.OnDied -= HandleEnemyDied;
        }

        /// <summary>싸우는 중이면 기물 능력을 돌리고, 시간이 갈수록 피해를 키우며, 오래 끌면 두 요새를 함께 닳게 한다 (같이 부서지면 우리가 이긴다).</summary>
        private void Update()
        {
            if (!fighting) return;
            abilities.Tick(Time.deltaTime);
            double rate = GetDamageScale(abilities.Clock);
            playerEntity.DamageScale = rate;
            enemyEntity.DamageScale = rate;
            if (!fighting || worn >= GetWearCount(abilities.Clock)) return;
            worn++;
            if (worn == 1 && storm != null) storm.Begin(playerEntity, enemyEntity);
            enemyEntity.Wear(GetWearRatio(worn));
            if (fighting) playerEntity.Wear(GetWearRatio(worn));
        }

        /// <summary>대결 시간에 따라 받는 피해에 곱할 배율을 구한다.</summary>
        /// <param name="clock">대결이 시작되고 지난 시간 (초)</param>
        /// <returns>배율 (1부터)</returns>
        public static double GetDamageScale(float clock)
        {
            return 1d + Math.Max(0d, clock - GROWTH_START) * GROWTH_RATE;
        }

        /// <summary>그 시간까지 요새가 닳아야 하는 횟수를 구한다.</summary>
        /// <param name="clock">대결이 시작되고 지난 시간 (초)</param>
        /// <returns>횟수</returns>
        public static int GetWearCount(float clock)
        {
            return Mathf.Max(0, Mathf.FloorToInt(clock - WEAR_START));
        }

        /// <summary>몇 번째로 닳는지에 따라 잃을 최대 체력 비율을 구한다.</summary>
        /// <param name="count">이번 대결에서 닳은 횟수 (1부터)</param>
        /// <returns>최대 체력 비율</returns>
        public static double GetWearRatio(int count)
        {
            return count * WEAR_STEP;
        }

        /// <summary>조립 모델대로 적 마차를 플레이어 마차 오른쪽에 같은 방향으로 세운다 (이미 서 있으면 바꾼다).</summary>
        /// <param name="layout">적 마차 조립 모델</param>
        /// <param name="faction">적 종족 (이동 요새·패시브)</param>
        public void Raise(WagonLayout layout, FactionData faction)
        {
            enemySide.Clear();
            EnemyLayout = layout;
            enemyFaction = faction;
            lane = playerWagon.transform.position + Vector3.right * map.LaneGap;
            enemyWagon.transform.SetPositionAndRotation(playerWagon.transform.position + Vector3.right * prepDistance, Quaternion.identity);
            enemyWagon.gameObject.SetActive(true);
            enemyEntity.Init(wagonData);
            ScaleHp(enemyEntity);
            enemyWagon.SetFortress(faction.Fortress);
            enemyWagon.Rebuild(layout, playerSide, enemySide, false);
            new WagonStatApplier(enemyEntity.Stats).Apply(layout);
            enemyWagon.ConfigureTurrets(layout, enemyEntity);
            enemyEntity.Refill();
            enemySide.Add(enemyEntity);
        }

        /// <summary>적 마차를 옆 자리로 옮긴다.</summary>
        /// <param name="deltaTime">프레임 시간 (초)</param>
        /// <returns>옆 자리에 닿았는지</returns>
        public bool Approach(float deltaTime)
        {
            enemyWagon.transform.position = Vector3.MoveTowards(enemyWagon.transform.position, lane, closeSpeed * deltaTime);
            return enemyWagon.transform.position == lane;
        }

        /// <summary>두 요새를 앉히기 시작하고 다 앉아 문을 열었는지 알린다.</summary>
        /// <returns>둘 다 싸울 준비가 됐는지</returns>
        public bool SitDown()
        {
            playerWagon.SetSeated(true);
            enemyWagon.SetSeated(true);
            return playerWagon.IsSettled && enemyWagon.IsSettled;
        }

        /// <summary>부서진 적 마차를 그 자리에서 기울인다.</summary>
        public void Collapse()
        {
            enemyWagon.transform.DORotate(new Vector3(0f, -12f, 14f), WRECK_DURATION * 0.4f).SetEase(Ease.OutBounce).SetLink(gameObject);
        }

        /// <summary>두 마차의 포탑·막사·체력 재생·기물 능력을 켜거나 끈다. 켤 때 준 피해를 새로 센다.</summary>
        /// <param name="on">싸울지</param>
        public void SetFighting(bool on)
        {
            if (on) tally.Clear();
            fighting = on;
            worn = 0;
            playerWagon.SetFiring(on);
            enemyWagon.SetFiring(on);
            playerEntity.SetRegenerating(on);
            enemyEntity.SetRegenerating(on);
            if (!on)
            {
                abilities.End();
                if (storm != null) storm.Stop();
                return;
            }
            playerTeam = new DuelTeam(playerWagon.Layout, playerWagon, new List<RunnerPart>(playerWagon.Bodies), playerFaction.Passives, wallet);
            enemyTeam = new DuelTeam(enemyWagon.Layout, enemyWagon, new List<RunnerPart>(enemyWagon.Bodies), enemyFaction.Passives);
            abilities.Begin(playerTeam, enemyTeam);
        }

        /// <summary>부서진 적 마차를 뒤에 남겨 두고, 끝나면 치운 뒤 알린다.</summary>
        /// <param name="finished">연출이 끝나면 부를 콜백</param>
        public void PlayWreck(Action finished)
        {
            enemyWagon.transform.DOMoveZ(-WRECK_BEHIND, WRECK_DURATION).SetRelative().SetEase(Ease.InQuad)
                .SetLink(gameObject)
                .OnComplete(() =>
                {
                    Clear();
                    finished();
                });
        }

        /// <summary>적 마차를 치운다 (병사는 싸움을 끌 때 막사가 치운다).</summary>
        public void Clear()
        {
            enemyWagon.gameObject.SetActive(false);
            enemySide.Clear();
            if (storm != null) storm.Stop();
        }

        /// <summary>마차 최대 체력에 대결 체력 배율을 건다.</summary>
        /// <param name="entity">마차</param>
        private void ScaleHp(Wagon entity)
        {
            entity.Stats.AddModifier(EStatType.MaxHp, new StatModifier(map.HpScale - 1d, EStatModType.PercentMult, hpSource));
        }

        /// <summary>플레이어 마차가 맞은 연출을 띄운다.</summary>
        /// <param name="entity">맞은 마차</param>
        /// <param name="result">받은 피해</param>
        private void HandlePlayerDamaged(Entity entity, DamageResult result)
        {
            RaiseHit(EDuelSide.Enemy, playerEntity.Struck, result, playerEntity.BrokeStruck);
            PlayHit(playerWagon, playerEntity, result);
        }

        /// <summary>적 마차가 맞은 피해를 모으고 맞은 연출을 띄운다.</summary>
        /// <param name="entity">맞은 마차</param>
        /// <param name="result">받은 피해</param>
        private void HandleEnemyDamaged(Entity entity, DamageResult result)
        {
            Record(result);
            RaiseHit(EDuelSide.Player, enemyEntity.Struck, result, enemyEntity.BrokeStruck);
            PlayHit(enemyWagon, enemyEntity, result);
        }

        /// <summary>적 병사가 맞은 피해를 모은다.</summary>
        /// <param name="unit">맞은 병사</param>
        /// <param name="result">받은 피해</param>
        private void HandleEnemyUnitDamaged(Entity unit, DamageResult result)
        {
            Record(result);
            RaiseHit(EDuelSide.Player, unit as IStatusTarget, result, unit.IsDead);
            if (result.Amount > 0d) damageText.Show(unit.TargetPoint.position, result, small: true);
        }

        /// <summary>우리 병사가 맞으면 적의 명중으로 알린다.</summary>
        /// <param name="unit">맞은 병사</param>
        /// <param name="result">피해 결과</param>
        private void HandlePlayerUnitDamaged(Entity unit, DamageResult result)
        {
            RaiseHit(EDuelSide.Enemy, unit as IStatusTarget, result, unit.IsDead);
            if (result.Amount > 0d) damageText.Show(unit.TargetPoint.position, result, true, true);
        }

        /// <summary>맞은 쪽과 때린 쪽의 사건을 알리고 병사 흡혈·공중군 끌어내리기를 처리하며, 직접 맞은 것이면 가시 피해를 돌려준다 (능력으로 부른 병사의 명중과 빔이 이어 때린 것은 세지 않는다).</summary>
        /// <param name="side">맞힌 편</param>
        /// <param name="target">맞은 병사나 기물, 차체면 null</param>
        /// <param name="result">피해 결과</param>
        /// <param name="killed">이 피해로 쓰러지거나 부서졌는지</param>
        private void RaiseHit(EDuelSide side, IStatusTarget target, DamageResult result, bool killed)
        {
            if (target == null) return;
            EDuelSide hurtSide = side == EDuelSide.Player ? EDuelSide.Enemy : EDuelSide.Player;
            RunnerPart body = target as RunnerPart;
            IPartAttacker attacker = result.Attacker as IPartAttacker;
            IStatusTarget striker = attacker is RunnerTurret turret ? turret.Body : attacker as RunnerEscort;
            bool counted = result.HitWeight > 0;
            double dealt = result.Amount * result.HitWeight;   // 빔은 첫 타격에서 한 번 뿜는 피해를 모두 센다
            if (body != null && dealt > 0d) abilities.Raise(new DuelEvent(ETrigger.Hurt, hurtSide, body.Part, body.Position, striker, dealt));
            if (body != null && dealt > 0d) ShareToLink(hurtSide, dealt);
            if (result.IsStatus || attacker == null) return;
            if (attacker is RunnerEscort dealer) dealer.Leech(result.Amount);
            if (target is RunnerEscort flyer && flyer.IsAirborne)
            {
                float pull = (float)attacker.Part.Traits.Sum(ETrait.AirPull);
                if (killed) abilities.Raise(new DuelEvent(ETrigger.AirKilled, side, attacker.Part, target.Position, target));
                else if (counted && attacker is RunnerTurret && pull > 0f) flyer.PullDown(pull);
            }
            if (counted && body != null) abilities.Raise(new DuelEvent(ETrigger.Struck, hurtSide, body.Part, body.Position, striker));
            if (killed && attacker is RunnerEscort killer && killer.Part.Traits.Has(ETrait.KillHeal)) killer.Refill();
            if (!(attacker is RunnerEscort escort) || escort.Piece == escort.Part.UnitPiece)
            {
                if (counted) abilities.Raise(new DuelEvent(ETrigger.Hit, side, attacker.Part, target.Position, target, 1d, default, 0d, dealt));
                if (counted && result.IsCritical) abilities.Raise(new DuelEvent(ETrigger.Critical, side, attacker.Part, target.Position, target));
                if (killed && body != null) abilities.Raise(new DuelEvent(ETrigger.Destroyed, side, attacker.Part, target.Position, target));
            }
            if (counted) DealThorns(hurtSide, target, striker);
        }

        /// <summary>맞은 편이 받은 피해 일부를 나눠 받는 상태이상이 걸린 상대 기물에게 준다 (나눈 피해는 다시 나누지 않는다).</summary>
        /// <param name="side">피해를 받은 편</param>
        /// <param name="amount">받은 피해</param>
        private void ShareToLink(EDuelSide side, double amount)
        {
            if (sharing) return;
            Wagon other = (side == EDuelSide.Player ? enemyWagon : playerWagon).WagonEntity;
            sharing = true;
            foreach (RunnerPart linked in other.Parts)
            {
                double ratio = linked.Status.ShareRatio;
                if (linked.Hp > 0d && ratio > 0d) linked.TakeDamage(new DamageContext(amount * ratio, 1d, default(EItemGrade), 1d, 1d, 0d, 1d, 0d, null, true));
            }
            sharing = false;
        }

        /// <summary>맞은 기물이나 병사의 가시로 공격자에게 피해를 준다 (가시 피해는 다시 반사되지 않는다).</summary>
        /// <param name="side">맞은 편</param>
        /// <param name="target">맞은 병사나 기물</param>
        /// <param name="striker">공격자의 몸, 폭발이면 null</param>
        private void DealThorns(EDuelSide side, IStatusTarget target, IStatusTarget striker)
        {
            PlacedPart owner = target is RunnerPart body ? body.Part : ((RunnerEscort)target).Part;
            double thorns = target is RunnerPart ? owner.Thorns : owner.Traits.Sum(ETrait.UnitThorns);
            if (target is RunnerPart shielded && shielded.Shield > 0d) thorns += owner.Traits.Sum(ETrait.ShieldThorns);
            if (thorns <= 0d || !(striker is IDamageable victim) || !striker.IsTargetable) return;
            victim.TakeDamage(new DamageContext(thorns, 1d, default(EItemGrade), 1d, 1d, 0d, 1d, 0d, owner, true));
            abilities.Raise(new DuelEvent(ETrigger.ThornsDealt, side, owner, target.Position, striker, 1d, default, 0d, thorns));
        }

        /// <summary>막은 공격의 피해를 공격자에게 돌려준다.</summary>
        /// <param name="part">막은 기물</param>
        /// <param name="context">막은 공격</param>
        private void HandleReflected(RunnerPart part, DamageContext context)
        {
            IDamageable striker = context.Attacker is RunnerTurret turret ? turret.Body : context.Attacker as RunnerEscort;
            if (striker == null) return;
            striker.TakeDamage(new DamageContext(context.Attack, context.SkillMultiplier, context.Grade, context.DamageRate, context.Multiplier, context.CritChance, context.CritDamage, 0d, part.Part, true));
        }

        /// <summary>우리 기물이 준 피해면 그 기물 몫으로 더한다.</summary>
        /// <param name="result">적이 받은 피해</param>
        private void Record(DamageResult result)
        {
            if (result.Attacker is IPartAttacker attacker) tally.Add(attacker.Part, result.Amount);
        }

        /// <summary>맞은 기물이나 요새에 맞은 연출을 틀고 맞는 소리를 낸다.</summary>
        /// <param name="wagon">맞은 마차 모형</param>
        /// <param name="entity">맞은 마차</param>
        /// <param name="result">피해 결과</param>
        private void PlayHit(RunnerWagon wagon, Wagon entity, DamageResult result)
        {
            RunnerPart struck = entity.Struck;
            wagon.PlayHit(struck, result);
            if (result.Amount > 0d) damageText.Show((struck != null ? struck.TargetPoint : entity.TargetPoint).position, result, entity == playerEntity);
            if (result.HitWeight > 0) Managers.Audio.PlaySfx(Defines.Resource.Audio.SFX_HIT);
        }

        /// <summary>플레이어 마차에서 일어난 사건을 능력에 넘기고, 기물이 부서졌으면 상대의 남은 기물 수를 보는 규칙도 다시 계산한다.</summary>
        /// <param name="duelEvent">일어난 사건</param>
        private void HandlePlayerTriggered(DuelEvent duelEvent)
        {
            if (duelEvent.Trigger == ETrigger.Broken && enemyWagon.Layout.Rival != null) enemyWagon.RefreshStats();
            bool acted = duelEvent.Trigger == ETrigger.SquadOut || (duelEvent.Trigger == ETrigger.Fired && duelEvent.Part.Data.Kind == EWagonPartKind.Turret);   // 병사의 공격은 뺀다
            if (fighting && acted) OnPartActed?.Invoke(duelEvent.Part, null);
            abilities.Raise(duelEvent.On(EDuelSide.Player));
        }

        /// <summary>우리 기물의 능력이 발동했으면 알린다.</summary>
        /// <param name="side">발동한 진영</param>
        /// <param name="part">발동한 기물</param>
        /// <param name="ability">발동한 능력</param>
        private void HandleAbilityFired(EDuelSide side, PlacedPart part, PieceAbility ability)
        {
            if (side == EDuelSide.Player) OnPartActed?.Invoke(part, ability);
        }

        /// <summary>적 마차에서 일어난 사건을 능력에 넘기고, 기물이 부서졌으면 상대의 남은 기물 수를 보는 규칙도 다시 계산한다.</summary>
        /// <param name="duelEvent">일어난 사건</param>
        private void HandleEnemyTriggered(DuelEvent duelEvent)
        {
            if (duelEvent.Trigger == ETrigger.Broken && playerWagon.Layout.Rival != null) playerWagon.RefreshStats();
            abilities.Raise(duelEvent.On(EDuelSide.Enemy));
        }

        /// <summary>적 마차가 부서졌음을 알린다.</summary>
        /// <param name="entity">부서진 적 마차</param>
        private void HandleEnemyDied(Entity entity)
        {
            OnEnemyWrecked?.Invoke();
        }
    }
}
