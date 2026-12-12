using System;
using System.Collections.Generic;
using Currencies;
using Items;
using Stats;
using UnityEngine;
using UnityEngine.Pool;

namespace Enemies
{
    // 정수와 전리품을 조각으로 풀에서 뿌리고, 조각이 플레이어에 닿을 때마다 그 몫을 지급한다
    public class RewardSpawner : MonoBehaviour
    {
        [SerializeField] private RewardPickup essencePrefab;
        [SerializeField] private Vector2Int essenceCountRange = new Vector2Int(5, 60);   // 정수 조각 수 최소·최대
        [SerializeField, Min(0f)] private float essenceCountPerDigit = 6f;                 // 총량이 10배가 될 때마다 늘어날 조각 수
        [SerializeField, Min(0)] private int essencePrewarm = 120;   // 시작할 때 미리 만들어 둘 정수 조각 수
        private ObjectPool<RewardPickup> essencePool;

        [SerializeField] private RewardPickup lootPrefab;            // 아이콘 빌보드 조각, 전리품 하나에 한 조각
        [SerializeField, Min(0)] private int lootPrewarm = 10;
        private ObjectPool<RewardPickup> lootPool;
        private readonly System.Random lootRandom = new System.Random();
        private readonly List<(LootData loot, int count)> rolledLoot = new List<(LootData loot, int count)>();

        private readonly Dictionary<RewardPickup, PendingReward> active = new Dictionary<RewardPickup, PendingReward>();   // 날고 있는 조각과 도착하면 줄 몫

        [SerializeField, Min(0f)] private float lifetime = 0.8f;  // 흩어진 뒤 쫓기 전까지 머무는 시간
        [SerializeField] private float chaseHeight = 1.2f;   // 플레이어 발밑에서 쫓을 지점까지의 높이
        private Player player;   // 쫓아갈 플레이어, Init으로 받는다

        [SerializeField] private string collectSfxKey = Defines.Resource.Audio.SFX_RESOURCE_GET;   // 조각이 닿을 때 효과음, 비우면 무음
        [SerializeField, Min(0f)] private float collectSfxInterval = 0.06f;   // 획득음 최소 간격 (초), 조각이 몰려도 겹치지 않게
        private float lastSfxTime = float.NegativeInfinity;

        // 날고 있는 조각이 돌아갈 풀과 도착하면 지급할 몫
        private readonly struct PendingReward
        {
            public readonly ObjectPool<RewardPickup> Pool;
            public readonly Action Grant;

            /// <summary>돌아갈 풀과 지급 동작을 묶는다.</summary>
            /// <param name="pool">조각이 돌아갈 풀</param>
            /// <param name="grant">도착하면 실행할 지급</param>
            public PendingReward(ObjectPool<RewardPickup> pool, Action grant)
            {
                Pool = pool;
                Grant = grant;
            }
        }

        /// <summary>정수·전리품 풀을 만들고 미리 채워 둔다.</summary>
        private void Awake()
        {
            essencePool = CreatePool(essencePrefab);
            Prewarm(essencePool, essencePrewarm);
            if (lootPrefab == null) return;
            lootPool = CreatePool(lootPrefab);
            Prewarm(lootPool, lootPrewarm);
        }

        /// <summary>count개를 꺼냈다가 반납해 풀을 미리 채운다.</summary>
        /// <param name="pool">채울 풀</param>
        /// <param name="count">미리 만들 개수</param>
        private static void Prewarm(ObjectPool<RewardPickup> pool, int count)
        {
            List<RewardPickup> temp = new List<RewardPickup>(count);
            for (int i = 0; i < count; i++)
            {
                temp.Add(pool.Get());
            }
            foreach (RewardPickup pickup in temp)
            {
                pool.Release(pickup);
            }
        }

        /// <summary>쫓아갈 플레이어를 받는다.</summary>
        /// <param name="target">생성된 플레이어</param>
        public void Init(Player target)
        {
            player = target;
        }

        /// <summary>풀을 정리한다.</summary>
        private void OnDestroy()
        {
            essencePool?.Dispose();
            lootPool?.Dispose();
        }

        /// <summary>기본 보상에 획득량 스탯을 곱하고 정수를 조각으로 나눠 position에서 뿌린다.</summary>
        /// <param name="position">뿌릴 위치</param>
        /// <param name="essence">획득량 스탯 적용 전 정수</param>
        public void Spawn(Vector3 position, double essence)
        {
            essence *= player.Stats.GetValue(EStatType.EssenceGain);
            if (essence <= 0) return;
            int count = PieceCount(essence, essenceCountRange, essenceCountPerDigit);
            double share = essence / count;
            for (int i = 0; i < count; i++)
            {
                Launch(essencePool, position, () => GrantEssence(share));
            }
        }

        /// <summary>드롭 테이블을 굴려 나온 전리품을 하나씩 아이콘 조각으로 position에서 뿌린다.</summary>
        /// <param name="position">뿌릴 위치</param>
        /// <param name="table">굴릴 드롭 테이블</param>
        public void SpawnLoot(Vector3 position, LootTable table)
        {
            if (lootPool == null || table == null) return;
            table.Roll(lootRandom, rolledLoot);
            foreach ((LootData loot, int count) in rolledLoot)
            {
                for (int i = 0; i < count; i++)
                {
                    RewardPickup pickup = Launch(lootPool, position, () => Managers.Player.Run.Loot.Add(loot, 1));
                    pickup.SetIcon(loot.Icon);
                }
            }
        }

        /// <summary>총량의 자릿수에 비례해 조각 수를 정한다.</summary>
        /// <param name="total">총량</param>
        /// <param name="range">조각 수 최소·최대</param>
        /// <param name="perDigit">10배마다 늘어날 조각 수</param>
        /// <returns>조각 수</returns>
        private static int PieceCount(double total, Vector2Int range, float perDigit)
        {
            int count = range.x + Mathf.RoundToInt(perDigit * (float)Math.Log10(Math.Max(total, 1d)));
            return Mathf.Clamp(count, Mathf.Max(1, range.x), Mathf.Max(1, range.x, range.y));
        }

        /// <summary>풀에서 조각을 꺼내 뿌리고 도착하면 줄 몫을 기억한다.</summary>
        /// <param name="pool">꺼낼 풀</param>
        /// <param name="position">뿌릴 위치</param>
        /// <param name="grant">도착하면 실행할 지급</param>
        /// <returns>뿌린 조각</returns>
        private RewardPickup Launch(ObjectPool<RewardPickup> pool, Vector3 position, Action grant)
        {
            RewardPickup pickup = pool.Get();
            pickup.Launch(position, player.transform, chaseHeight, lifetime);
            active[pickup] = new PendingReward(pool, grant);
            return pickup;
        }

        /// <summary>prefab 조각 풀을 만든다.</summary>
        /// <param name="prefab">조각 프리팹</param>
        /// <returns>만든 풀</returns>
        private ObjectPool<RewardPickup> CreatePool(RewardPickup prefab)
        {
            return new ObjectPool<RewardPickup>(
                () => CreatePickup(prefab),
                pickup => pickup.gameObject.SetActive(true),
                pickup => pickup.gameObject.SetActive(false),
                pickup => { if (pickup != null) Destroy(pickup.gameObject); });
        }

        /// <summary>조각을 이 스포너 아래에 만들고 도착 이벤트를 연결한다.</summary>
        /// <param name="prefab">조각 프리팹</param>
        /// <returns>만든 조각</returns>
        private RewardPickup CreatePickup(RewardPickup prefab)
        {
            RewardPickup pickup = Instantiate(prefab, transform);
            pickup.OnArrived += Collect;
            return pickup;
        }

        /// <summary>조각의 몫을 지급하고 획득음을 낸 뒤 풀에 돌려보낸다.</summary>
        /// <param name="pickup">도착한 조각</param>
        private void Collect(RewardPickup pickup)
        {
            if (!active.Remove(pickup, out PendingReward reward)) return;
            reward.Grant();
            if (!string.IsNullOrEmpty(collectSfxKey) && Time.time - lastSfxTime >= collectSfxInterval)
            {
                lastSfxTime = Time.time;
                Managers.Audio.PlaySfx(collectSfxKey);
            }
            reward.Pool.Release(pickup);
        }

        /// <summary>날아오던 조각을 모두 즉시 지급한다 (정산 직전에 부른다).</summary>
        public void CollectAll()
        {
            foreach (RewardPickup pickup in new List<RewardPickup>(active.Keys))
            {
                Collect(pickup);
            }
        }

        /// <summary>정수를 지급하고 이번 판 기록에도 더한다.</summary>
        /// <param name="amount">지급할 정수</param>
        private static void GrantEssence(double amount)
        {
            Managers.Player.Currency.Add(ECurrencyType.Essence, amount);
            Managers.Player.Run.AddEssence(amount);
        }
    }
}
