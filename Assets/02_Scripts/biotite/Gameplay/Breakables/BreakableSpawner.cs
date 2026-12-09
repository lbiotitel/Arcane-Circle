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
    // 전투 모드(안전 구역 밖)일 때만 현재 단계의 대상을 풀에서 꺼내 세우고, 부서지면 보상을 뿌린 뒤 잠시 후 다시 세운다
    public class BreakableSpawner : MonoBehaviour
    {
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
        private Player player;   // 황금 확률 스탯을 읽을 플레이어, Init으로 받는다

        [SerializeField] private FeverTimerUI feverUI;   // 황금 대상 남은 시간 표시, 비우면 표시 안 함
        [SerializeField] private TargetHpUI hpUI;        // 현재 대상 체력 표시, 비우면 표시 안 함

        private EventManager events;   // 구독한 이벤트 매니저 (해제할 때 Managers 없이도 쓰려고 보관)
        private bool active;           // 전투 모드라 대상을 세워 둘지

        public int CurrentStage => currentStage;
        public BreakableObjectData CurrentData => sequence != null ? sequence.Get(currentStage) : null;

        /// <summary>황금 확률 스탯을 읽을 플레이어를 받고, 이미 전투 모드면 첫 대상을 세운다.</summary>
        /// <param name="target">생성된 플레이어</param>
        public void Init(Player target)
        {
            player = target;
            if (debrisSpawner != null) debrisSpawner.Init(player);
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

        /// <summary>안전 구역을 나가면 세우고, 들어오면 거둔다.</summary>
        /// <param name="e">전투 모드 변경 이벤트</param>
        private void HandleBattleModeChanged(BattleModeChangedEvent e)
        {
            SetActive(e.IsBattle);
        }

        /// <summary>켜면 대상이 없을 때 세우고, 끄면 지금 대상을 보상 없이 풀로 돌려보낸다.</summary>
        /// <param name="value">세워 둘지</param>
        private void SetActive(bool value)
        {
            active = value;
            if (active)
            {
                if (current == null) Spawn();
            }
            else
            {
                ReleaseCurrent();
                if (hpUI != null) hpUI.Hide();
            }
        }

        /// <summary>지금 대상이 있으면 풀로 돌려보낸다.</summary>
        private void ReleaseCurrent()
        {
            if (current == null) return;
            pools[current.Data.Prefab].Release(current);
            current = null;
        }

        /// <summary>단계를 바꾸고 지금 대상을 거둔다. 전투 모드면 새 단계 대상을 바로 세운다.</summary>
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
            if (active) Spawn();
            return true;
        }

        /// <summary>지금 대상이 황금이면 남은 시간을 보여 주고 아니면 숨긴다.</summary>
        private void Update()
        {
            if (feverUI == null) return;
            if (current != null && current.IsGolden) feverUI.Show(current.EscapeRemaining, sequence.GoldenTimeLimit);
            else feverUI.Hide();
        }

        /// <summary>풀을 정리한다 (예약한 재생성은 destroyCancellationToken으로 취소된다).</summary>
        private void OnDestroy()
        {
            foreach (ObjectPool<BreakableObject> pool in pools.Values)
            {
                pool.Dispose();
            }
            pools.Clear();
        }

        /// <summary>현재 단계 데이터의 프리팹 풀에서 대상을 꺼내 생성 위치에 세운다.</summary>
        private void Spawn()
        {
            BreakableObjectData data = sequence != null ? sequence.Get(currentStage) : null;
            if (data == null || data.Prefab == null)
            {
                Logger.LogWarning($"[BreakableSpawner] stage {currentStage} has no data or prefab.");
                return;
            }
            Transform point = spawnPoint != null ? spawnPoint : transform;
            current = GetPool(data.Prefab).Get();
            current.transform.SetPositionAndRotation(point.position, point.rotation);
            if (debrisSpawner != null) debrisSpawner.Prepare(current);   // 팝인으로 크기가 0이 되기 전에 조각 수를 정한다
            bool golden = player != null && UnityEngine.Random.value < player.Stats.GetValue(EStatType.GoldenChance);
            current.Init(data, golden, golden ? sequence.GoldenHpMultiplier : 1f, sequence.GoldenTimeLimit);
            if (hpUI != null) hpUI.Show(data.DisplayName, current.Hp, current.MaxHp);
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

        /// <summary>조각을 터뜨리고 보상을 뿌린 뒤 대상을 풀에 돌려보내고 재생성을 기다린다. 황금이면 보상에 배율을 곱하고 확률로 티켓을 준다.</summary>
        /// <param name="obj">부서진 대상</param>
        private void HandleBroken(BreakableObject obj)
        {
            if (debrisSpawner != null) debrisSpawner.Play(obj);
            if (rewardSpawner != null)
            {
                double multiplier = obj.IsGolden ? sequence.GoldenRewardMultiplier : 1d;
                rewardSpawner.Spawn(obj.TargetPoint.position, obj.Data.GoldReward * multiplier, sequence.GetEssenceReward(currentStage) * multiplier);
            }
            if (obj.IsGolden && player != null && UnityEngine.Random.value < player.Stats.GetValue(EStatType.TicketChance)) Managers.Player.Currency.Add(ECurrencyType.Ticket, 1d);
            ReleaseAndRespawn(obj);
        }

        /// <summary>제한 시간이 지난 황금 대상을 보상 없이 거두고 다시 세운다.</summary>
        /// <param name="obj">사라질 대상</param>
        private void HandleEscaped(BreakableObject obj)
        {
            ReleaseAndRespawn(obj);
        }

        /// <summary>대상을 풀에 돌려보내고 재생성을 기다린다.</summary>
        /// <param name="obj">돌려보낼 대상</param>
        private void ReleaseAndRespawn(BreakableObject obj)
        {
            if (obj != current) return;   // 이미 거둔 대상이 늦게 알려 오면 무시
            current = null;
            pools[obj.Data.Prefab].Release(obj);
            RespawnAsync(destroyCancellationToken).Forget();
        }

        /// <summary>respawnDelay만큼 기다렸다가 다음 대상을 세운다. 스포너가 파괴되면 취소된다.</summary>
        /// <param name="token">스포너 파괴 시 취소되는 토큰</param>
        private async UniTaskVoid RespawnAsync(CancellationToken token)
        {
            bool canceled = await UniTask.Delay(TimeSpan.FromSeconds(respawnDelay), cancellationToken: token).SuppressCancellationThrow();
            if (!canceled && active && current == null)   // 기다리는 사이 안전 구역에 들어왔거나 이미 세웠으면 건너뛴다
            {
                Spawn();
            }
        }
    }
}
