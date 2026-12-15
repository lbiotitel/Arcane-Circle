using System;
using System.Collections.Generic;
using Combat;
using DG.Tweening;
using Stats;
using UnityEngine;
using WagonSystem;

namespace RunSystem
{
    // 마차 대결 한 판: 두 진영의 전투원 목록을 들고, 준비할 때 왼쪽에 세운 적 마차를 나란히 달리게 하고, 싸움을 켜고 끄며 맞은 연출을 띄우고 준 피해를 모은다
    public class RunnerDuel : MonoBehaviour
    {
        [SerializeField] private RunnerWagon enemyWagon;    // 적 마차 모형·포탑·막사
        [SerializeField] private Wagon enemyEntity;         // 적 마차 전투 개체
        public RunnerWagon EnemyWagon => enemyWagon;

        [SerializeField, Min(1f)] private float prepDistance = 16f;   // 준비 중 적 마차가 왼쪽 화면 밖에 서 있는 거리 (m)
        [SerializeField, Min(1f)] private float closeSpeed = 3f;       // 출발 뒤 옆 자리로 옮겨 가는 속도 (m/초)
        private Vector3 lane;   // 적 마차가 싸울 때 달리는 옆 자리
        public float PrepDistance => prepDistance;
        public WagonLayout EnemyLayout { get; private set; }   // 이번 적 마차 조립 모델

        private const float WRECK_BEHIND = 35f;       // 부서진 마차가 뒤로 처지는 거리 (m)
        private const float WRECK_DURATION = 1.6f;    // 부서진 마차가 기울며 뒤로 처지는 시간 (초)

        private RunnerWagon playerWagon;
        private Wagon playerEntity;
        private WagonData wagonData;   // 두 마차가 같이 쓰는 초기 스탯
        private RunMapData map;        // 옆 자리 간격·체력 배율
        private readonly object hpSource = new object();
        private readonly object powerSource = new object();
        private static readonly EStatType[] PowerStats = { EStatType.MaxHp, EStatType.Damage, EStatType.Attack };   // 적 배율을 거는 스탯 (피해는 포탑, 공격력은 병사가 따른다)

        private readonly List<Entity> playerSide = new List<Entity>();
        private readonly List<Entity> enemySide = new List<Entity>();
        public List<Entity> PlayerSide => playerSide;   // 플레이어 마차와 살아 있는 병사
        public List<Entity> EnemySide => enemySide;     // 적 마차와 살아 있는 병사, 적이 없으면 빔

        public Vector3 Center => playerWagon.transform.position + Vector3.left * (map.LaneGap * 0.5f);   // 두 마차 가운데
        public float Width => map.LaneGap + playerWagon.ViewReach + enemyWagon.ViewReach;                 // 두 마차를 다리·바퀴까지 감싸는 폭 (m)

        public float EnemyHpRatio => (float)(enemyEntity.Hp / enemyEntity.MaxHp);   // 적 마차에 남은 체력 (0~1)

        private readonly DuelTally tally = new DuelTally();
        public DuelTally Tally => tally;   // 이번(준비 중이면 지난) 대결에서 우리 부품이 준 피해

        public event Action OnEnemyWrecked;   // 적 마차 체력이 0이 됨

        /// <summary>플레이어 마차와 공용 스탯·맵 규칙을 받아 진영을 만들고 적 마차를 치워 둔다.</summary>
        /// <param name="wagon">플레이어 마차 모형</param>
        /// <param name="entity">플레이어 마차 전투 개체</param>
        /// <param name="data">마차 초기 스탯</param>
        /// <param name="rules">옆 자리 간격·체력 배율</param>
        /// <param name="road">적 마차 바퀴도 굴릴 배경</param>
        public void Init(RunnerWagon wagon, Wagon entity, WagonData data, RunMapData rules, RunnerTreadmill road)
        {
            playerWagon = wagon;
            playerEntity = entity;
            wagonData = data;
            map = rules;
            playerSide.Add(playerEntity);
            ScaleHp(playerEntity);
            playerEntity.OnDamaged += HandlePlayerDamaged;
            enemyEntity.OnDamaged += HandleEnemyDamaged;
            enemyEntity.OnDied += HandleEnemyDied;
            enemyWagon.OnUnitDamaged += HandleEnemyUnitDamaged;
            playerEntity.SetFrontSide(-1f);
            enemyEntity.SetFrontSide(1f);
            enemyWagon.Init(road);
            Clear();
        }

        /// <summary>구독을 푼다.</summary>
        private void OnDestroy()
        {
            if (playerEntity != null) playerEntity.OnDamaged -= HandlePlayerDamaged;
            if (enemyWagon != null) enemyWagon.OnUnitDamaged -= HandleEnemyUnitDamaged;
            if (enemyEntity == null) return;
            enemyEntity.OnDamaged -= HandleEnemyDamaged;
            enemyEntity.OnDied -= HandleEnemyDied;
        }

        /// <summary>조립 모델대로 적 마차를 플레이어 마차 왼쪽에 같은 방향으로 세운다 (이미 서 있으면 바꾼다).</summary>
        /// <param name="layout">적 마차 조립 모델</param>
        /// <param name="power">적 체력·공격 배율</param>
        /// <param name="fortress">적 종족의 이동 요새, 없으면 null</param>
        public void Raise(WagonLayout layout, float power, FortressData fortress)
        {
            enemySide.Clear();
            EnemyLayout = layout;
            lane = playerWagon.transform.position + Vector3.left * map.LaneGap;
            enemyWagon.transform.SetPositionAndRotation(playerWagon.transform.position + Vector3.left * prepDistance, Quaternion.identity);
            enemyWagon.gameObject.SetActive(true);
            enemyEntity.Init(wagonData);
            ScaleHp(enemyEntity);
            foreach (EStatType type in PowerStats) enemyEntity.Stats.AddModifier(type, new StatModifier(power - 1d, EStatModType.PercentMult, powerSource));
            enemyWagon.SetFortress(fortress);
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

        /// <summary>두 마차의 포탑·막사·체력 재생을 켜거나 끈다. 켤 때 준 피해를 새로 센다.</summary>
        /// <param name="on">싸울지</param>
        public void SetFighting(bool on)
        {
            if (on) tally.Clear();
            playerWagon.SetFiring(on);
            enemyWagon.SetFiring(on);
            playerEntity.SetRegenerating(on);
            enemyEntity.SetRegenerating(on);
        }

        /// <summary>부서진 적 마차를 기울이며 뒤로 처지게 하고, 끝나면 치운 뒤 알린다.</summary>
        /// <param name="finished">연출이 끝나면 부를 콜백</param>
        public void PlayWreck(Action finished)
        {
            Transform wreck = enemyWagon.transform;
            DOTween.Sequence()
                .Append(wreck.DOMoveZ(-WRECK_BEHIND, WRECK_DURATION).SetRelative().SetEase(Ease.InQuad))
                .Join(wreck.DORotate(new Vector3(0f, -12f, 14f), WRECK_DURATION * 0.4f).SetEase(Ease.OutBounce))
                .SetLink(gameObject)
                .OnComplete(() =>
                {
                    Clear();
                    finished();
                });
        }

        /// <summary>적 마차를 치운다 (병사는 싸움을 끌 때 막사가 치운다).</summary>
        private void Clear()
        {
            enemyWagon.gameObject.SetActive(false);
            enemySide.Clear();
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
            PlayHit(playerWagon);
        }

        /// <summary>적 마차가 맞은 피해를 모으고 맞은 연출을 띄운다.</summary>
        /// <param name="entity">맞은 마차</param>
        /// <param name="result">받은 피해</param>
        private void HandleEnemyDamaged(Entity entity, DamageResult result)
        {
            Record(result);
            PlayHit(enemyWagon);
        }

        /// <summary>적 병사가 맞은 피해를 모은다.</summary>
        /// <param name="unit">맞은 병사</param>
        /// <param name="result">받은 피해</param>
        private void HandleEnemyUnitDamaged(Entity unit, DamageResult result)
        {
            Record(result);
        }

        /// <summary>우리 부품이 준 피해면 그 부품 몫으로 더한다.</summary>
        /// <param name="result">적이 받은 피해</param>
        private void Record(DamageResult result)
        {
            if (result.Attacker is IPartAttacker attacker) tally.Add(attacker.Part, result.Amount);
        }

        /// <summary>맞은 마차를 튀기고 번쩍이며 맞는 소리를 낸다.</summary>
        /// <param name="wagon">맞은 마차 모형</param>
        private void PlayHit(RunnerWagon wagon)
        {
            wagon.PlayHit();
            Managers.Audio.PlaySfx(Defines.Resource.Audio.SFX_HIT);
        }

        /// <summary>적 마차가 부서졌음을 알린다.</summary>
        /// <param name="entity">부서진 적 마차</param>
        private void HandleEnemyDied(Entity entity)
        {
            OnEnemyWrecked?.Invoke();
        }
    }
}
