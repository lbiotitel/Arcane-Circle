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

namespace Breakables
{
    // 전투 모드일 때 현재 단계의 적을 정해진 수만큼 구역 안에 세워 돌아다니게 하고, 부서지면 보상을 뿌린 뒤 잠시 후 다시 채운다, R로 단계 보스에 도전한다
    public class BreakableSpawner : MonoBehaviour
    {
        private const string FEVER_TITLE = "Fever!";
        private const string BOSS_TITLE = "BOSS";

        [SerializeField] private BreakableSequenceData sequence;
        [SerializeField, Min(0)] private int currentStage;

        [SerializeField] private BreakableObject enemyPrefab;                      // 모든 단계가 함께 쓰는 스프라이트 적 (스프라이트만 바꿔 씀)
        [SerializeField] private Vector2Int aliveRange = new Vector2Int(15, 20);   // 동시에 세워 둘 일반 적 수 최소·최대
        [SerializeField] private Vector3 areaSize = new Vector3(24f, 0f, 20f);     // 적이 생기고 돌아다니는 구역 크기 (자기 위치 중심)
        [SerializeField, Min(0f)] private float respawnDelay = 0.3f;
        private ObjectPool<BreakableObject> pool;
        private readonly List<BreakableObject> alive = new List<BreakableObject>();
        private int aliveTarget;   // 이번 전투에서 유지할 일반 적 수

        [SerializeField] private DamageTextSpawner damageText;
        [SerializeField] private string hitSfxKey = Defines.Resource.Audio.SFX_HIT;   // 맞을 때 효과음, 비우면 무음
        [SerializeField] private RewardSpawner rewardSpawner;
        [SerializeField] private FeverTimerUI feverUI;   // 황금·보스 남은 시간 표시, 비우면 표시 안 함
        [SerializeField] private TargetHpUI hpUI;        // 황금·보스 체력과 보스 안내 표시, 비우면 표시 안 함

        private Player player;         // 확률 스탯과 R 입력을 받을 플레이어, Init으로 받는다
        private BreakRecord record;    // 보스 도전 조건을 읽을 파괴 기록, Init으로 받는다
        private EventManager events;   // 구독한 이벤트 매니저 (해제할 때 Managers 없이도 쓰려고 보관)
        private bool active;           // 전투 모드라 적을 세워 둘지

        private BreakableObject boss;     // 도전 중인 보스, 없으면 null
        private BreakableObject golden;   // 살아 있는 황금 적 (한 번에 1마리), 없으면 null
        private int bossCooldown;         // 다시 도전하기까지 남은 초

        public int CurrentStage => currentStage;
        public BreakableObjectData CurrentData => sequence != null ? sequence.Get(currentStage) : null;

        #region 공통

        /// <summary>플레이어와 파괴 기록을 받아 R 입력·기록 변경을 구독하고, 이미 전투 모드면 적을 세운다.</summary>
        /// <param name="target">생성된 플레이어</param>
        /// <param name="breakRecord">보스 도전 조건을 읽을 파괴 기록</param>
        public void Init(Player target, BreakRecord breakRecord)
        {
            player = target;
            record = breakRecord;
            if (player != null) player.Input.OnBossChallenge += HandleBossChallenge;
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
            if (player != null) player.Input.OnBossChallenge -= HandleBossChallenge;
            if (record != null)
            {
                record.OnChanged -= HandleRecordChanged;
                record.OnBossDefeated -= HandleBossRecorded;
            }
            pool?.Dispose();
        }

        /// <summary>보스가 있으면 보스, 없으면 황금의 남은 시간을 보여 주고 둘 다 없으면 숨긴다.</summary>
        private void Update()
        {
            if (feverUI == null) return;
            BreakableObject timed = boss != null ? boss : golden;
            if (timed != null && timed.TimeLimit > 0f) feverUI.Show(boss != null ? BOSS_TITLE : FEVER_TITLE, timed.EscapeRemaining, timed.TimeLimit);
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

        /// <summary>단계를 바꾸고 모든 적을 거둔다 (보스전이면 실패). 전투 모드면 새 단계 적을 바로 채운다.</summary>
        /// <param name="stage">바꿀 단계 순번</param>
        /// <returns>범위 안이라 바꿨는지</returns>
        public bool SetStage(int stage)
        {
            if (sequence == null || stage < 0 || stage >= sequence.Count)
            {
                return false;
            }
            currentStage = stage;
            ReleaseAll();
            if (active) FillAlive();
            return true;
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
        private void Release(BreakableObject obj)
        {
            alive.Remove(obj);
            if (obj == boss) boss = null;
            if (obj == golden) golden = null;
            pool.Release(obj);
        }

        /// <summary>일반 적이 목표 수보다 적으면 모자란 만큼 세운다.</summary>
        private void FillAlive()
        {
            int normals = alive.Count - (boss != null ? 1 : 0);
            for (int i = normals; i < aliveTarget; i++) SpawnNormal();
        }

        /// <summary>풀에서 적을 꺼내 구역 안 무작위 위치에 세우고 돌아다니게 한다.</summary>
        /// <param name="data">세울 적 데이터</param>
        /// <param name="isGolden">황금 적인지</param>
        /// <param name="hpMultiplier">체력 배율</param>
        /// <param name="sizeMultiplier">크기 배율</param>
        /// <param name="timeLimit">제한 시간 (초), 0이면 없음</param>
        /// <param name="ownHpBar">머리 위 자기 체력 막대를 쓸지 (황금·보스는 위쪽 큰 막대)</param>
        /// <returns>세운 적</returns>
        private BreakableObject SpawnTarget(BreakableObjectData data, bool isGolden, float hpMultiplier, float sizeMultiplier, float timeLimit, bool ownHpBar)
        {
            if (pool == null) pool = CreatePool();
            BreakableObject obj = pool.Get();
            obj.transform.SetPositionAndRotation(RandomPoint(), Quaternion.identity);
            obj.Init(data, isGolden, hpMultiplier, sizeMultiplier, timeLimit, ownHpBar);
            if (obj.TryGetComponent(out WanderMover mover)) mover.Init(transform.position, areaSize);
            alive.Add(obj);
            return obj;
        }

        /// <summary>구역 안 바닥의 무작위 위치를 고른다.</summary>
        /// <returns>월드 위치</returns>
        private Vector3 RandomPoint()
        {
            return transform.position + new Vector3(UnityEngine.Random.Range(-0.5f, 0.5f) * areaSize.x, 0f, UnityEngine.Random.Range(-0.5f, 0.5f) * areaSize.z);
        }

        /// <summary>적 프리팹 풀을 만든다.</summary>
        /// <returns>새 풀</returns>
        private ObjectPool<BreakableObject> CreatePool()
        {
            return new ObjectPool<BreakableObject>(
                CreateObject,
                obj => obj.gameObject.SetActive(true),
                obj => obj.gameObject.SetActive(false),
                obj => { if (obj != null) Destroy(obj.gameObject); });
        }

        /// <summary>적 프리팹을 이 스포너 아래에 만들고 이벤트를 연결한다.</summary>
        /// <returns>만든 적</returns>
        private BreakableObject CreateObject()
        {
            BreakableObject obj = Instantiate(enemyPrefab, transform);
            obj.OnDamaged += HandleDamaged;
            obj.OnBroken += HandleBroken;
            obj.OnEscaped += HandleEscaped;
            return obj;
        }

        /// <summary>황금·보스면 위쪽 체력 막대를 갱신하고 데미지 숫자와 피격음을 낸다.</summary>
        /// <param name="obj">맞은 적</param>
        /// <param name="result">피해 결과</param>
        private void HandleDamaged(BreakableObject obj, DamageResult result)
        {
            if (hpUI != null && obj == TopHpTarget) hpUI.SetHp(obj.Hp, obj.MaxHp);
            if (damageText != null) damageText.Show(obj.TargetPoint.position, result);
            if (!string.IsNullOrEmpty(hitSfxKey)) Managers.Audio.PlaySfx(hitSfxKey);
        }

        /// <summary>부서진 적을 보스·일반으로 나눠 처리한다.</summary>
        /// <param name="obj">부서진 적</param>
        private void HandleBroken(BreakableObject obj)
        {
            if (!alive.Contains(obj)) return;   // 이미 거둔 적이 늦게 알려 오면 무시
            if (obj == boss) HandleBossBroken(obj);
            else HandleNormalBroken(obj);
        }

        /// <summary>제한 시간 안에 못 부순 적을 보상 없이 거두고 다시 채운다 (보스면 실패).</summary>
        /// <param name="obj">사라질 적</param>
        private void HandleEscaped(BreakableObject obj)
        {
            if (!alive.Contains(obj)) return;
            bool wasBoss = obj == boss;
            ReleaseAndRefill(obj);
            if (wasBoss) FailBoss();
        }

        /// <summary>부서진 자리에서 보상을 뿌린다.</summary>
        /// <param name="obj">부서진 적</param>
        /// <param name="rewardMultiplier">보상 배율</param>
        private void PlayBreak(BreakableObject obj, double rewardMultiplier)
        {
            if (rewardSpawner != null) rewardSpawner.Spawn(obj.TargetPoint.position, obj.Data.GoldReward * rewardMultiplier, sequence.GetEssenceReward(currentStage) * rewardMultiplier);
        }

        /// <summary>적을 거두고 위쪽 체력 막대를 맞춘 뒤 잠시 후 모자란 적을 채운다.</summary>
        /// <param name="obj">거둘 적</param>
        private void ReleaseAndRefill(BreakableObject obj)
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

        /// <summary>위쪽 큰 체력 막대에 보일 적 (보스 > 황금), 없으면 null.</summary>
        private BreakableObject TopHpTarget => boss != null ? boss : golden;

        /// <summary>보스나 황금이 있으면 위쪽 체력 막대를 그 적으로 다시 그리고, 없으면 숨긴다.</summary>
        private void RefreshTopHp()
        {
            if (hpUI == null) return;
            BreakableObject target = TopHpTarget;
            if (target == null)
            {
                hpUI.Hide();
                return;
            }
            string displayName = target == boss ? $"보스 {target.Data.DisplayName}" : target.Data.DisplayName;
            hpUI.Show(displayName, target.Hp, target.MaxHp);
        }

        #endregion

        #region 일반 적

        /// <summary>현재 단계 적을 세운다. 살아 있는 황금이 없을 때만 확률로 황금이 된다.</summary>
        private void SpawnNormal()
        {
            BreakableObjectData data = CurrentData;
            if (data == null || enemyPrefab == null)
            {
                Logger.LogWarning($"[BreakableSpawner] stage {currentStage} has no data or enemy prefab.");
                return;
            }
            bool isGolden = golden == null && player != null && UnityEngine.Random.value < player.Stats.GetValue(EStatType.GoldenChance);
            BreakableObject obj = SpawnTarget(data, isGolden, isGolden ? sequence.GoldenHpMultiplier : 1f, 1f, isGolden ? sequence.GoldenTimeLimit : 0f, !isGolden);
            if (!isGolden) return;
            golden = obj;
            RefreshTopHp();
        }

        /// <summary>파괴를 기록하고 보상(황금이면 배율·티켓)을 준 뒤 거두고 다시 채운다.</summary>
        /// <param name="obj">부서진 적</param>
        private void HandleNormalBroken(BreakableObject obj)
        {
            events?.Publish(new BreakableBrokenEvent { Id = obj.Data.Id, IsGolden = obj.IsGolden });
            PlayBreak(obj, obj.IsGolden ? sequence.GoldenRewardMultiplier : 1d);
            if (obj.IsGolden && player != null && UnityEngine.Random.value < player.Stats.GetValue(EStatType.TicketChance)) Managers.Player.Currency.Add(ECurrencyType.Ticket, 1d);
            ReleaseAndRefill(obj);
        }

        #endregion

        #region 보스

        /// <summary>도전할 수 있으면 일반 적들 사이에 보스를 한 마리 더 세운다.</summary>
        private void HandleBossChallenge()
        {
            if (!CanStartBoss()) return;
            boss = SpawnTarget(CurrentData, false, sequence.BossHpMultiplier, sequence.BossSizeMultiplier, sequence.BossTimeLimit, false);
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
            BreakableObjectData data = CurrentData;
            return data != null && record != null && record.CanChallengeBoss(data.Id, sequence.BossChallengeKills);
        }

        /// <summary>보스 처치를 알리고 보상·티켓을 준 뒤 거둔다.</summary>
        /// <param name="obj">부서진 보스</param>
        private void HandleBossBroken(BreakableObject obj)
        {
            events?.Publish(new BossDefeatedEvent { Id = obj.Data.Id });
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

        /// <summary>파괴 기록이 바뀌면 보스 안내를 갱신한다.</summary>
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
