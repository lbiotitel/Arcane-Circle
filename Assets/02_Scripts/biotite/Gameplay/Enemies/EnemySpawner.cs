using System;
using System.Collections.Generic;
using System.Threading;
using Combat;
using Currencies;
using Cysharp.Threading.Tasks;
using GameEvents;
using Stats;
using UnityEngine;
using UnityEngine.Pool;

namespace Enemies
{
    // 전투 모드일 때 받은 단계 적을 정해진 수만큼 구역 안에 세워 돌아다니게 하고, 부서지면 보상을 뿌린 뒤 잠시 후 다시 채운다, 요청을 받으면 일반 적을 거두고 제자리 보스만 세운다
    public class EnemySpawner : MonoBehaviour
    {
        private const string BOSS_TITLE = "BOSS";
        private const float BLOOD_HEIGHT = 0.5f;   // 처치 피를 터뜨릴 발 위 높이 (m)

        private EnemySequenceData sequence;   // 프리즘·보스 배율을 읽을 단계 목록, Init으로 받는다
        private EnemyData stageData;          // 지금 세울 적, ApplyStage로 받는다
        private double stageEssence;          // 지금 단계 적의 기본 정수 보상

        private Enemy enemyPrefab;                                       // 모든 단계가 함께 쓰는 스프라이트 적, 풀을 만들 때 어드레서블에서 받는다
        [SerializeField] private Vector2Int aliveRange = new Vector2Int(15, 20);   // 동시에 세워 둘 일반 적 수 최소·최대
        [SerializeField] private Vector3 areaSize = new Vector3(24f, 0f, 20f);     // 적이 생기고 돌아다니는 구역 크기 (자기 위치 중심)
        [SerializeField, Min(0f)] private float respawnDelay = 0.3f;
        private ObjectPool<Enemy> pool;
        private readonly List<Enemy> alive = new List<Enemy>();
        private int aliveTarget;   // 이번 전투에서 유지할 일반 적 수

        [SerializeField] private DamageTextSpawner damageText;
        [SerializeField] private string hitSfxKey = Defines.Resource.Audio.SFX_HIT;   // 맞을 때 효과음, 비우면 무음
        [SerializeField] private RewardSpawner rewardSpawner;

        private ParticleSystem bloodPrefab;   // 처치 때 터뜨릴 피 파티클, 처음 쓸 때 어드레서블에서 받는다
        private ObjectPool<ParticleSystem> bloodPool;
        private readonly List<(ParticleSystem fx, float remaining)> bloods = new List<(ParticleSystem fx, float remaining)>();   // 재생 중인 피와 반납까지 남은 시간

        [SerializeField] private FeverTimerUI feverUI;   // 보스 남은 시간 표시, 비우면 표시 안 함
        [SerializeField] private TargetHpUI hpUI;        // 보스 체력과 보스 안내 표시, 비우면 표시 안 함

        private Player player;         // 확률 스탯을 읽을 플레이어, Init으로 받는다
        private KillRecord record;     // 보스 도전 조건을 읽을 처치 기록, Init으로 받는다
        private EventManager events;   // 구독한 이벤트 매니저 (해제할 때 Managers 없이도 쓰려고 보관)
        private bool active;           // 전투 모드라 적을 세워 둘지

        private Enemy boss;     // 도전 중인 보스, 없으면 null
        private Enemy prism;    // 살아 있는 프리즘 적 (한 번에 1마리), 없으면 null
        private int bossCooldown;         // 다시 도전하기까지 남은 초

        public bool IsActive => active;
        public bool IsBossFight => boss != null;

        #region 공통

        /// <summary>플레이어·처치 기록·단계 목록을 받아 기록 변경을 구독하고, 이미 전투 모드면 적을 세운다.</summary>
        /// <param name="target">생성된 플레이어</param>
        /// <param name="killRecord">보스 도전 조건을 읽을 처치 기록</param>
        /// <param name="stageSequence">프리즘·보스 배율을 읽을 단계 목록</param>
        public void Init(Player target, KillRecord killRecord, EnemySequenceData stageSequence)
        {
            player = target;
            record = killRecord;
            sequence = stageSequence;
            if (record != null)
            {
                record.OnChanged += HandleRecordChanged;
                record.OnBossDefeated += HandleBossRecorded;
            }
            SetActive(player != null && player.IsBattle);
        }

        /// <summary>전투 모드 변경 이벤트를 구독한다.</summary>
        private void OnEnable()
        {
            events = Managers.Event;
            events.Subscribe<BattleModeChangedEvent>(HandleBattleModeChanged);
        }

        /// <summary>전투 모드 변경 이벤트 구독을 해제한다.</summary>
        private void OnDisable()
        {
            events?.Unsubscribe<BattleModeChangedEvent>(HandleBattleModeChanged);
            events = null;
        }

        /// <summary>입력·기록 구독을 풀고 풀을 정리한다 (예약한 재생성·쿨타임은 destroyCancellationToken으로 취소된다).</summary>
        private void OnDestroy()
        {
            if (record != null)
            {
                record.OnChanged -= HandleRecordChanged;
                record.OnBossDefeated -= HandleBossRecorded;
            }
            pool?.Dispose();
            bloodPool?.Dispose();
        }

        /// <summary>다 터진 피를 풀에 돌려주고, 보스가 있으면 남은 시간을 보여 주며 없으면 숨긴다.</summary>
        private void Update()
        {
            TickBlood(Time.deltaTime);
            if (feverUI == null) return;
            if (boss != null && boss.TimeLimit > 0f) feverUI.Show(BOSS_TITLE, boss.EscapeRemaining, boss.TimeLimit);
            else feverUI.Hide();
        }

        /// <summary>안전 구역을 나가면 세우고, 전투가 끝나면 거둔다.</summary>
        /// <param name="e">전투 모드 변경 이벤트</param>
        private void HandleBattleModeChanged(BattleModeChangedEvent e)
        {
            SetActive(e.IsBattle);
        }

        /// <summary>켜면 이번 전투의 적 수를 정해 채우고, 끄면 모든 적을 보상 없이 거둔다 (보스전이면 실패).</summary>
        /// <param name="value">세워 둘지</param>
        private void SetActive(bool value)
        {
            active = value;
            if (active)
            {
                aliveTarget = UnityEngine.Random.Range(aliveRange.x, aliveRange.y + 1);
                FillAlive();
                return;
            }
            ReleaseAll();
        }

        /// <summary>세울 적을 바꾸고 모든 적을 거둔다 (보스전이면 실패). 전투 중이면 새 적을 바로 채운다.</summary>
        /// <param name="data">세울 적 데이터</param>
        /// <param name="essenceReward">그 적의 기본 정수 보상</param>
        public void ApplyStage(EnemyData data, double essenceReward)
        {
            stageData = data;
            stageEssence = essenceReward;
            ReleaseAll();
            if (active) FillAlive();
            RefreshBossPrompt();
        }

        /// <summary>살아 있는 적을 모두 풀로 돌려보낸다. 보스였으면 실패로 처리한다.</summary>
        private void ReleaseAll()
        {
            bool wasBoss = boss != null;
            for (int i = alive.Count - 1; i >= 0; i--) Release(alive[i]);
            if (wasBoss) FailBoss();
            RefreshTopHp();
        }

        /// <summary>적 하나를 목록에서 빼고 풀로 돌려보낸다.</summary>
        /// <param name="obj">거둘 적</param>
        private void Release(Enemy obj)
        {
            alive.Remove(obj);
            if (obj == boss) boss = null;
            if (obj == prism) prism = null;
            pool.Release(obj);
        }

        /// <summary>보스전이 아니면 일반 적이 목표 수가 될 때까지 세운다.</summary>
        private void FillAlive()
        {
            if (boss != null) return;   // 보스전 중에는 보스만 남긴다
            for (int i = alive.Count; i < aliveTarget; i++) SpawnNormal();
        }

        /// <summary>풀에서 적을 꺼내 세운다. 제자리 적은 구역 가운데에 멈춰 두고, 아니면 무작위 위치에서 돌아다니게 한다.</summary>
        /// <param name="data">세울 적 데이터</param>
        /// <param name="isPrism">프리즘 적인지</param>
        /// <param name="stationary">움직이지 않는 허수아비로 세울지</param>
        /// <param name="hpMultiplier">체력 배율</param>
        /// <param name="sizeMultiplier">크기 배율</param>
        /// <param name="timeLimit">제한 시간 (초), 0이면 없음</param>
        /// <param name="ownHpBar">머리 위 자기 체력 막대를 쓸지 (보스는 위쪽 큰 막대)</param>
        /// <returns>세운 적</returns>
        private Enemy SpawnTarget(EnemyData data, bool isPrism, float hpMultiplier, float sizeMultiplier, float timeLimit, bool ownHpBar, bool stationary)
        {
            if (pool == null) pool = CreatePool();
            Enemy obj = pool.Get();
            obj.transform.SetPositionAndRotation(stationary ? transform.position : RandomPoint(), Quaternion.identity);
            obj.Init(data, isPrism, hpMultiplier, sizeMultiplier, timeLimit, ownHpBar);
            if (obj.TryGetComponent(out WanderMover mover))
            {
                mover.enabled = !stationary;   // 풀에서 다시 쓰므로 일반 적은 매번 다시 켠다
                if (!stationary) mover.Init(transform.position, areaSize);
            }
            alive.Add(obj);
            return obj;
        }

        /// <summary>구역 안 바닥의 무작위 위치를 고른다.</summary>
        /// <returns>월드 위치</returns>
        private Vector3 RandomPoint()
        {
            return transform.position + new Vector3(UnityEngine.Random.Range(-0.5f, 0.5f) * areaSize.x, 0f, UnityEngine.Random.Range(-0.5f, 0.5f) * areaSize.z);
        }

        /// <summary>어드레서블에서 공통 적 프리팹을 받아 풀을 만든다.</summary>
        /// <returns>새 풀</returns>
        private ObjectPool<Enemy> CreatePool()
        {
            enemyPrefab = Managers.Resource.Get<GameObject>(Defines.Resource.Prefab.SPRITE_ENEMY).GetComponent<Enemy>();
            return new ObjectPool<Enemy>(
                CreateObject,
                obj => obj.gameObject.SetActive(true),
                obj => obj.gameObject.SetActive(false),
                obj => { if (obj != null) Destroy(obj.gameObject); });
        }

        /// <summary>적 프리팹을 이 스포너 아래에 만들고 이벤트를 연결한다.</summary>
        /// <returns>만든 적</returns>
        private Enemy CreateObject()
        {
            Enemy obj = Instantiate(enemyPrefab, transform);
            obj.OnDamaged += HandleDamaged;
            obj.OnBroken += HandleBroken;
            obj.OnEscaped += HandleEscaped;
            return obj;
        }

        /// <summary>보스면 위쪽 체력 막대를 갱신하고 데미지 숫자와 피격음을 낸다.</summary>
        /// <param name="obj">맞은 적</param>
        /// <param name="result">피해 결과</param>
        private void HandleDamaged(Enemy obj, DamageResult result)
        {
            if (hpUI != null && obj == boss) hpUI.SetHp(obj.Hp, obj.MaxHp);
            if (damageText != null) damageText.Show(obj.TargetPoint.position, result);
            if (!string.IsNullOrEmpty(hitSfxKey)) Managers.Audio.PlaySfx(hitSfxKey);
        }

        /// <summary>부서진 적을 보스·일반으로 나눠 처리한다.</summary>
        /// <param name="obj">부서진 적</param>
        private void HandleBroken(Enemy obj)
        {
            if (!alive.Contains(obj)) return;   // 이미 거둔 적이 늦게 알려 오면 무시
            if (obj == boss) HandleBossBroken(obj);
            else HandleNormalBroken(obj);
        }

        /// <summary>제한 시간 안에 못 부순 적을 보상 없이 거두고 다시 채운다 (보스면 실패).</summary>
        /// <param name="obj">사라질 적</param>
        private void HandleEscaped(Enemy obj)
        {
            if (!alive.Contains(obj)) return;
            bool wasBoss = obj == boss;
            ReleaseAndRefill(obj);
            if (wasBoss) FailBoss();
        }

        /// <summary>부서진 자리에서 보상을 뿌린다.</summary>
        /// <param name="obj">부서진 적</param>
        /// <param name="rewardMultiplier">보상 배율</param>
        private void PlayBreak(Enemy obj, double rewardMultiplier)
        {
            PlayBlood(obj.transform.position + Vector3.up * BLOOD_HEIGHT);
            if (rewardSpawner != null) rewardSpawner.Spawn(obj.TargetPoint.position, obj.Data.GoldReward * rewardMultiplier, stageEssence * rewardMultiplier);
        }

        /// <summary>풀에서 피 파티클을 꺼내 그 자리에서 처음부터 터뜨린다.</summary>
        /// <param name="position">터뜨릴 월드 위치</param>
        private void PlayBlood(Vector3 position)
        {
            if (bloodPool == null) bloodPool = CreateBloodPool();
            ParticleSystem fx = bloodPool.Get();
            fx.transform.position = position;
            fx.Clear(true);
            fx.Play(true);
            ParticleSystem.MainModule main = fx.main;
            bloods.Add((fx, main.duration + main.startLifetime.constantMax));
        }

        /// <summary>재생 시간이 끝난 피 파티클을 풀에 돌려준다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        private void TickBlood(float deltaTime)
        {
            for (int i = bloods.Count - 1; i >= 0; i--)
            {
                (ParticleSystem fx, float remaining) blood = bloods[i];
                blood.remaining -= deltaTime;
                if (blood.remaining > 0f)
                {
                    bloods[i] = blood;
                    continue;
                }
                bloods.RemoveAt(i);
                bloodPool.Release(blood.fx);
            }
        }

        /// <summary>어드레서블에서 피 파티클 프리팹을 받아 이 스포너 아래에 만드는 풀을 만든다.</summary>
        /// <returns>새 풀</returns>
        private ObjectPool<ParticleSystem> CreateBloodPool()
        {
            bloodPrefab = Managers.Resource.Get<GameObject>(Defines.Resource.Prefab.ENEMY_DEATH_BLOOD).GetComponent<ParticleSystem>();
            return new ObjectPool<ParticleSystem>(
                () => Instantiate(bloodPrefab, transform),
                fx => fx.gameObject.SetActive(true),
                fx => fx.gameObject.SetActive(false),
                fx => { if (fx != null) Destroy(fx.gameObject); });
        }

        /// <summary>적을 거두고 위쪽 체력 막대를 맞춘 뒤 잠시 후 모자란 적을 채운다.</summary>
        /// <param name="obj">거둘 적</param>
        private void ReleaseAndRefill(Enemy obj)
        {
            Release(obj);
            RefreshTopHp();
            RefillAsync(destroyCancellationToken).Forget();
        }

        /// <summary>재생성 지연만큼 기다렸다가 전투 중이면 모자란 적을 채운다.</summary>
        /// <param name="token">스포너가 사라지면 취소</param>
        private async UniTaskVoid RefillAsync(CancellationToken token)
        {
            bool canceled = await UniTask.Delay(TimeSpan.FromSeconds(respawnDelay), cancellationToken: token).SuppressCancellationThrow();
            if (!canceled && active) FillAlive();   // 기다리는 사이 전투가 끝났으면 건너뛴다
        }

        /// <summary>보스가 있으면 위쪽 체력 막대를 보스로 다시 그리고, 없으면 숨긴다.</summary>
        private void RefreshTopHp()
        {
            if (hpUI == null) return;
            if (boss == null)
            {
                hpUI.Hide();
                return;
            }
            hpUI.Show($"보스 {boss.Data.DisplayName}", boss.Hp, boss.MaxHp);
        }

        #endregion

        #region 일반 적

        /// <summary>받은 단계 적을 세운다. 살아 있는 프리즘이 없을 때만 확률로 프리즘이 된다.</summary>
        private void SpawnNormal()
        {
            if (stageData == null)
            {
                Logger.LogWarning("[EnemySpawner] no stage data.");
                return;
            }
            bool isPrism = prism == null && player != null && UnityEngine.Random.value < player.Stats.GetValue(EStatType.PrismChance);
            Enemy obj = SpawnTarget(stageData, isPrism, isPrism ? sequence.PrismHpMultiplier : 1f, 1f, isPrism ? sequence.PrismTimeLimit : 0f, true, false);
            if (isPrism) prism = obj;
        }

        /// <summary>파괴를 기록하고 보상(프리즘이면 배율·티켓)을 준 뒤 거두고 다시 채운다.</summary>
        /// <param name="obj">부서진 적</param>
        private void HandleNormalBroken(Enemy obj)
        {
            events?.Publish(new EnemyKilledEvent { Id = obj.Data.Id, IsPrism = obj.IsPrism });
            PlayBreak(obj, obj.IsPrism ? sequence.PrismRewardMultiplier : 1d);
            if (obj.IsPrism && player != null && UnityEngine.Random.value < player.Stats.GetValue(EStatType.TicketChance)) Managers.Player.Currency.Add(ECurrencyType.Ticket, 1d);
            ReleaseAndRefill(obj);
        }

        #endregion

        #region 보스

        /// <summary>도전할 수 있으면 일반 적을 보상 없이 모두 거두고, 구역 가운데에 움직이지 않는 보스만 세운다.</summary>
        /// <returns>보스를 세웠는지</returns>
        public bool TryStartBoss()
        {
            if (!CanStartBoss()) return false;
            return true;
            for (int i = alive.Count - 1; i >= 0; i--) Release(alive[i]);
            boss = SpawnTarget(stageData, false, sequence.BossHpMultiplier, sequence.BossSizeMultiplier, sequence.BossTimeLimit, false, true);
            RefreshTopHp();
            RefreshBossPrompt();
        }

        /// <summary>전투 중이고 보스전이 아니며 쿨타임이 끝났고 조건을 채웠는지 확인한다.</summary>
        /// <returns>도전할 수 있는지</returns>
        private bool CanStartBoss()
        {
            return active && boss == null && bossCooldown <= 0 && IsBossAvailable();
        }

        /// <summary>현재 단계 보스가 아직 처치되지 않았고 파괴 수 조건을 채웠는지 확인한다.</summary>
        /// <returns>보스 도전 조건을 채웠는지</returns>
        private bool IsBossAvailable()
        {
            return stageData != null && sequence != null && record != null && record.CanChallengeBoss(stageData.Id, sequence.BossChallengeKills);
        }

        /// <summary>보상·티켓을 주고 거둔 뒤 보스 처치를 알린다 (알림을 받아 단계가 바뀔 수 있어 마지막에 보낸다).</summary>
        /// <param name="obj">부서진 보스</param>
        private void HandleBossBroken(Enemy obj)
        {
            string id = obj.Data.Id;
            events?.Publish(new BossDefeatedEvent { Id = id });
            PlayBreak(obj, sequence.BossRewardMultiplier);
            Managers.Player.Currency.Add(ECurrencyType.Ticket, 1d);
            ReleaseAndRefill(obj);
            RefreshBossPrompt();
        }

        /// <summary>보스전을 실패로 끝내고 재도전 쿨타임을 센다.</summary>
        private void FailBoss()
        {
            BossCooldownAsync(destroyCancellationToken).Forget();
        }

        /// <summary>재도전 쿨타임을 1초씩 줄이며 안내를 갱신한다.</summary>
        /// <param name="token">스포너가 사라지면 취소</param>
        private async UniTaskVoid BossCooldownAsync(CancellationToken token)
        {
            for (bossCooldown = sequence.BossRetryCooldown; bossCooldown > 0; bossCooldown--)
            {
                RefreshBossPrompt();
                if (await UniTask.Delay(TimeSpan.FromSeconds(1), cancellationToken: token).SuppressCancellationThrow()) return;
            }
            RefreshBossPrompt();
        }

        /// <summary>처치 기록이 바뀌면 보스 안내를 갱신한다.</summary>
        /// <param name="id">기록이 바뀐 대상 id</param>
        /// <param name="count">새 파괴 횟수</param>
        private void HandleRecordChanged(string id, int count)
        {
            RefreshBossPrompt();
        }

        /// <summary>보스 처치가 기록되면 보스 안내를 갱신한다.</summary>
        /// <param name="id">처치한 보스 id</param>
        private void HandleBossRecorded(string id)
        {
            RefreshBossPrompt();
        }

        /// <summary>보스 도전 가능 여부와 쿨타임에 맞게 안내 글자를 쓴다.</summary>
        private void RefreshBossPrompt()
        {
            if (hpUI == null) return;
            if (boss != null || !IsBossAvailable()) hpUI.SetBossPrompt(null);
            else if (bossCooldown > 0) hpUI.SetBossPrompt($"보스 재도전까지 {bossCooldown}초");
            else hpUI.SetBossPrompt("보스 도전 [R]");
        }

        #endregion
    }
}
