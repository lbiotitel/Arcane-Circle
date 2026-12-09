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
    // 전투 모드(안전 구역 밖)일 때만 현재 단계의 대상을 풀에서 꺼내 세우고, 부서지면 보상을 뿌린 뒤 잠시 후 다시 세운다, R로 단계 보스에 도전한다
    public class BreakableSpawner : MonoBehaviour
    {
        private const string FEVER_TITLE = "Fever!";
        private const string BOSS_TITLE = "BOSS";

        [SerializeField] private BreakableSequenceData sequence;
        [SerializeField, Min(0)] private int currentStage;

        [SerializeField] private Transform spawnPoint;              // 비우면 자기 위치
        [SerializeField, Min(0f)] private float respawnDelay = 0.3f;
        private readonly Dictionary<GameObject, ObjectPool<BreakableObject>> pools = new Dictionary<GameObject, ObjectPool<BreakableObject>>();
        private BreakableObject current;

        [SerializeField] private DamageTextSpawner damageText;
        [SerializeField] private string hitSfxKey = Defines.Resource.Audio.SFX_HIT;   // 맞을 때 효과음, 비우면 무음

        [SerializeField] private RewardSpawner rewardSpawner;
        [SerializeField] private DebrisSpawner debrisSpawner;   // 부서질 때 조각 연출, 비우면 연출 없음

        [SerializeField] private FeverTimerUI feverUI;   // 황금·보스 남은 시간 표시, 비우면 표시 안 함
        [SerializeField] private TargetHpUI hpUI;        // 현재 대상 체력·보스 안내 표시, 비우면 표시 안 함

        private Player player;         // 확률 스탯과 R 입력을 받을 플레이어, Init으로 받는다
        private BreakRecord record;    // 보스 도전 조건을 읽을 파괴 기록, Init으로 받는다

        private EventManager events;   // 구독한 이벤트 매니저 (해제할 때 Managers 없이도 쓰려고 보관)
        private bool active;           // 전투 모드라 대상을 세워 둘지

        private bool bossActive;       // 지금 대상이 보스인지
        private int bossCooldown;      // 다시 도전하기까지 남은 초

        public int CurrentStage => currentStage;
        public BreakableObjectData CurrentData => sequence != null ? sequence.Get(currentStage) : null;

        #region 공통

        /// <summary>플레이어와 파괴 기록을 받아 R 입력·기록 변경을 구독하고, 이미 전투 모드면 첫 대상을 세운다.</summary>
        /// <param name="target">생성된 플레이어</param>
        /// <param name="breakRecord">보스 도전 조건을 읽을 파괴 기록</param>
        public void Init(Player target, BreakRecord breakRecord)
        {
            player = target;
            record = breakRecord;
            if (debrisSpawner != null) debrisSpawner.Init(player);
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
            foreach (ObjectPool<BreakableObject> pool in pools.Values)
            {
                pool.Dispose();
            }
            pools.Clear();
        }

        /// <summary>제한 시간이 있는 대상(황금·보스)이면 남은 시간을 보여 주고 아니면 숨긴다.</summary>
        private void Update()
        {
            if (feverUI == null) return;
            if (current != null && current.TimeLimit > 0f) feverUI.Show(bossActive ? BOSS_TITLE : FEVER_TITLE, current.EscapeRemaining, current.TimeLimit);
            else feverUI.Hide();
        }

        /// <summary>안전 구역을 나가면 세우고, 들어오면 거둔다.</summary>
        /// <param name="e">전투 모드 변경 이벤트</param>
        private void HandleBattleModeChanged(BattleModeChangedEvent e)
        {
            SetActive(e.IsBattle);
        }

        /// <summary>켜면 대상이 없을 때 세우고, 끄면 지금 대상을 보상 없이 거둔다 (보스전이면 실패).</summary>
        /// <param name="value">세워 둘지</param>
        private void SetActive(bool value)
        {
            active = value;
            if (active)
            {
                if (current == null) SpawnNormal();
                return;
            }
            ReleaseCurrent();
            if (hpUI != null) hpUI.Hide();
        }

        /// <summary>단계를 바꾸고 지금 대상을 거둔다 (보스전이면 실패). 전투 모드면 새 단계 대상을 바로 세운다.</summary>
        /// <param name="stage">바꿀 단계 순번</param>
        /// <returns>범위 안이라 바꿨는지</returns>
        public bool SetStage(int stage)
        {
            if (sequence == null || stage < 0 || stage >= sequence.Count)
            {
                return false;
            }
            currentStage = stage;
            ReleaseCurrent();
            if (active) SpawnNormal();
            return true;
        }

        /// <summary>지금 대상이 있으면 풀로 돌려보낸다. 보스였으면 실패로 처리한다.</summary>
        private void ReleaseCurrent()
        {
            if (current == null) return;
            pools[current.Data.Prefab].Release(current);
            current = null;
            if (bossActive) FailBoss();
        }

        /// <summary>데이터의 프리팹 풀에서 대상을 꺼내 생성 위치에 세우고 체력 막대를 맞춘다.</summary>
        /// <param name="data">세울 대상 데이터</param>
        /// <param name="golden">황금 대상인지</param>
        /// <param name="hpMultiplier">체력 배율</param>
        /// <param name="sizeMultiplier">크기 배율</param>
        /// <param name="timeLimit">제한 시간 (초), 0이면 없음</param>
        /// <param name="displayName">체력 막대 위에 쓸 이름</param>
        private void SpawnTarget(BreakableObjectData data, bool golden, float hpMultiplier, float sizeMultiplier, float timeLimit, string displayName)
        {
            Transform point = spawnPoint != null ? spawnPoint : transform;
            current = GetPool(data.Prefab).Get();
            current.transform.SetPositionAndRotation(point.position, point.rotation);
            if (debrisSpawner != null) debrisSpawner.Prepare(current);   // 팝인으로 크기가 0이 되기 전에 조각 수를 정한다
            current.Init(data, golden, hpMultiplier, sizeMultiplier, timeLimit);
            if (hpUI != null) hpUI.Show(displayName, current.Hp, current.MaxHp);
            RefreshBossPrompt();
        }

        /// <summary>프리팹의 풀을 반환한다. 없으면 만든다.</summary>
        /// <param name="prefab">대상 프리팹</param>
        /// <returns>그 프리팹 전용 풀</returns>
        private ObjectPool<BreakableObject> GetPool(GameObject prefab)
        {
            if (pools.TryGetValue(prefab, out ObjectPool<BreakableObject> pool))
            {
                return pool;
            }
            pool = new ObjectPool<BreakableObject>(
                () => CreateObject(prefab),
                obj => obj.gameObject.SetActive(true),
                obj => obj.gameObject.SetActive(false),
                obj => { if (obj != null) Destroy(obj.gameObject); });
            pools.Add(prefab, pool);
            return pool;
        }

        /// <summary>프리팹을 이 스포너 아래에 만들고 이벤트를 연결한다.</summary>
        /// <param name="prefab">대상 프리팹 (BreakableObject 필요)</param>
        /// <returns>만든 대상</returns>
        private BreakableObject CreateObject(GameObject prefab)
        {
            GameObject instance = Instantiate(prefab, transform);
            BreakableObject obj = instance.GetComponent<BreakableObject>();
            obj.OnDamaged += HandleDamaged;
            obj.OnBroken += HandleBroken;
            obj.OnEscaped += HandleEscaped;
            return obj;
        }

        /// <summary>체력 막대를 갱신하고 데미지 숫자와 피격음을 낸다.</summary>
        /// <param name="obj">맞은 대상</param>
        /// <param name="result">계산된 피해</param>
        private void HandleDamaged(BreakableObject obj, DamageResult result)
        {
            if (hpUI != null && obj == current) hpUI.SetHp(obj.Hp, obj.MaxHp);
            if (damageText != null)
            {
                damageText.Show(obj.TargetPoint.position, result);
            }
            if (!string.IsNullOrEmpty(hitSfxKey))
            {
                Managers.Audio.PlaySfx(hitSfxKey);
            }
        }

        /// <summary>보스면 보스 처치, 아니면 일반 파괴로 처리한다.</summary>
        /// <param name="obj">부서진 대상</param>
        private void HandleBroken(BreakableObject obj)
        {
            if (obj != current) return;   // 이미 거둔 대상이 늦게 알려 오면 무시
            if (bossActive) HandleBossBroken(obj);
            else HandleNormalBroken(obj);
        }

        /// <summary>제한 시간이 지난 대상을 보상 없이 거둔다. 보스면 실패로 처리한다.</summary>
        /// <param name="obj">사라질 대상</param>
        private void HandleEscaped(BreakableObject obj)
        {
            if (obj != current) return;
            if (bossActive) FailBoss();
            ReleaseAndRespawn(obj);
        }

        /// <summary>조각을 터뜨리고 보상을 뿌린다.</summary>
        /// <param name="obj">부서진 대상</param>
        /// <param name="rewardMultiplier">보상 배율</param>
        private void PlayBreak(BreakableObject obj, double rewardMultiplier)
        {
            if (debrisSpawner != null) debrisSpawner.Play(obj);
            if (rewardSpawner != null) rewardSpawner.Spawn(obj.TargetPoint.position, obj.Data.GoldReward * rewardMultiplier, sequence.GetEssenceReward(currentStage) * rewardMultiplier);
        }

        /// <summary>대상을 풀에 돌려보내고 재생성을 기다린다.</summary>
        /// <param name="obj">돌려보낼 대상</param>
        private void ReleaseAndRespawn(BreakableObject obj)
        {
            current = null;
            pools[obj.Data.Prefab].Release(obj);
            RespawnAsync(destroyCancellationToken).Forget();
        }

        /// <summary>respawnDelay만큼 기다렸다가 일반 대상을 세운다. 스포너가 파괴되면 취소된다.</summary>
        /// <param name="token">스포너 파괴 시 취소되는 토큰</param>
        private async UniTaskVoid RespawnAsync(CancellationToken token)
        {
            bool canceled = await UniTask.Delay(TimeSpan.FromSeconds(respawnDelay), cancellationToken: token).SuppressCancellationThrow();
            if (!canceled && active && current == null)   // 기다리는 사이 안전 구역에 들어왔거나 이미 세웠으면 건너뛴다
            {
                SpawnNormal();
            }
        }

        #endregion

        #region 일반 대상

        /// <summary>현재 단계 대상을 세운다. 황금 확률에 걸리면 황금으로 세운다.</summary>
        private void SpawnNormal()
        {
            BreakableObjectData data = CurrentData;
            if (data == null || data.Prefab == null)
            {
                Logger.LogWarning($"[BreakableSpawner] stage {currentStage} has no data or prefab.");
                return;
            }
            bool golden = player != null && UnityEngine.Random.value < player.Stats.GetValue(EStatType.GoldenChance);
            SpawnTarget(data, golden, golden ? sequence.GoldenHpMultiplier : 1f, 1f, golden ? sequence.GoldenTimeLimit : 0f, data.DisplayName);
        }

        /// <summary>파괴를 알리고 보상을 뿌린 뒤 다시 세운다. 황금이면 보상에 배율을 곱하고 확률로 티켓을 준다.</summary>
        /// <param name="obj">부서진 대상</param>
        private void HandleNormalBroken(BreakableObject obj)
        {
            events?.Publish(new BreakableBrokenEvent { Id = obj.Data.Id, IsGolden = obj.IsGolden });
            PlayBreak(obj, obj.IsGolden ? sequence.GoldenRewardMultiplier : 1d);
            if (obj.IsGolden && player != null && UnityEngine.Random.value < player.Stats.GetValue(EStatType.TicketChance)) Managers.Player.Currency.Add(ECurrencyType.Ticket, 1d);
            ReleaseAndRespawn(obj);
        }

        #endregion

        #region 보스

        /// <summary>R을 누르면 조건이 될 때 지금 대상을 거두고 보스를 세운다.</summary>
        private void HandleBossChallenge()
        {
            if (!CanStartBoss()) return;
            BreakableObjectData data = CurrentData;
            ReleaseCurrent();
            bossActive = true;
            SpawnTarget(data, false, sequence.BossHpMultiplier, sequence.BossSizeMultiplier, sequence.BossTimeLimit, $"보스 {data.DisplayName}");
        }

        /// <summary>전투 중이고 보스전·쿨타임이 아니며 기록상 도전할 수 있는지 반환한다.</summary>
        /// <returns>지금 보스를 시작할 수 있는지</returns>
        private bool CanStartBoss()
        {
            return active && !bossActive && bossCooldown <= 0 && IsBossAvailable();
        }

        /// <summary>현재 단계 보스가 기록상 도전 가능한지 반환한다 (쿨타임과 무관).</summary>
        /// <returns>도전 가능한지</returns>
        private bool IsBossAvailable()
        {
            BreakableObjectData data = CurrentData;
            return data != null && record != null && record.CanChallengeBoss(data.Id, sequence.BossChallengeKills);
        }

        /// <summary>보스 처치를 알리고 보상 배율·확정 티켓을 준 뒤 일반 대상으로 돌아간다.</summary>
        /// <param name="obj">부서진 보스</param>
        private void HandleBossBroken(BreakableObject obj)
        {
            bossActive = false;
            events?.Publish(new BossDefeatedEvent { Id = obj.Data.Id });
            PlayBreak(obj, sequence.BossRewardMultiplier);
            Managers.Player.Currency.Add(ECurrencyType.Ticket, 1d);
            ReleaseAndRespawn(obj);
        }

        /// <summary>보스전을 실패로 끝내고 재도전 쿨타임을 시작한다.</summary>
        private void FailBoss()
        {
            bossActive = false;
            BossCooldownAsync(destroyCancellationToken).Forget();
        }

        /// <summary>1초마다 쿨타임을 줄이며 안내를 갱신한다. 스포너가 파괴되면 취소된다.</summary>
        /// <param name="token">스포너 파괴 시 취소되는 토큰</param>
        private async UniTaskVoid BossCooldownAsync(CancellationToken token)
        {
            for (bossCooldown = sequence.BossRetryCooldown; bossCooldown > 0; bossCooldown--)
            {
                RefreshBossPrompt();
                if (await UniTask.Delay(TimeSpan.FromSeconds(1), cancellationToken: token).SuppressCancellationThrow()) return;
            }
            RefreshBossPrompt();
        }

        /// <summary>파괴 횟수가 바뀌면 보스 안내를 갱신한다.</summary>
        /// <param name="id">대상 id</param>
        /// <param name="count">새 횟수</param>
        private void HandleRecordChanged(string id, int count)
        {
            RefreshBossPrompt();
        }

        /// <summary>보스 처치가 기록되면 보스 안내를 갱신한다.</summary>
        /// <param name="id">처치한 보스의 대상 id</param>
        private void HandleBossRecorded(string id)
        {
            RefreshBossPrompt();
        }

        /// <summary>도전 가능하면 "보스 도전 [R]", 쿨타임 중이면 남은 초를 쓰고, 아니면 숨긴다.</summary>
        private void RefreshBossPrompt()
        {
            if (hpUI == null) return;
            if (bossActive || !IsBossAvailable()) hpUI.SetBossPrompt(null);
            else if (bossCooldown > 0) hpUI.SetBossPrompt($"보스 재도전까지 {bossCooldown}초");
            else hpUI.SetBossPrompt("보스 도전 [R]");
        }

        #endregion
    }
}
