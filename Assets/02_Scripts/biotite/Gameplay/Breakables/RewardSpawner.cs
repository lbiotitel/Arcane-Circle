using System;
using System.Collections.Generic;
using Currencies;
using Stats;
using UnityEngine;
using UnityEngine.Pool;

namespace Breakables
{
    // 보상을 여러 조각으로 나눠 풀에서 뿌리고, 조각이 플레이어에 닿을 때마다 몫을 지급한다
    public class RewardSpawner : MonoBehaviour
    {
        [SerializeField] private RewardPickup goldPrefab;
        [SerializeField] private Vector2Int goldCountRange = new Vector2Int(3, 30);   // 골드 조각 수 최소·최대
        [SerializeField, Min(0f)] private float goldCountPerDigit = 6f;              // 총량이 10배가 될 때마다 늘어날 조각 수

        [SerializeField] private RewardPickup essencePrefab;
        [SerializeField] private Vector2Int essenceCountRange = new Vector2Int(5, 60);   // 정수 조각 수 최소·최대
        [SerializeField, Min(0f)] private float essenceCountPerDigit = 6f;                 // 총량이 10배가 될 때마다 늘어날 조각 수

        [SerializeField, Min(0)] private int goldPrewarm = 60;       // 시작할 때 미리 만들어 둘 골드 조각 수
        [SerializeField, Min(0)] private int essencePrewarm = 120;   // 시작할 때 미리 만들어 둘 정수 조각 수

        private readonly Dictionary<ECurrencyType, ObjectPool<RewardPickup>> pools = new Dictionary<ECurrencyType, ObjectPool<RewardPickup>>();
        private readonly List<RewardPickup> active = new List<RewardPickup>();

        [SerializeField, Min(0f)] private float lifetime = 0.8f;  // 흩어진 뒤 쫓기 전까지 머무는 시간
        [SerializeField] private float chaseHeight = 1.2f;   // 플레이어 발밑에서 쫓을 지점까지의 높이
        private Player player;   // 쫓아갈 플레이어, Init으로 받는다

        [SerializeField] private string collectSfxKey = Defines.Resource.Audio.SFX_RESOURCE_GET;   // 조각이 닿을 때 효과음, 비우면 무음
        [SerializeField, Min(0f)] private float collectSfxInterval = 0.06f;   // 획득음 최소 간격 (초), 조각이 몰려도 겹치지 않게
        private float lastSfxTime = float.NegativeInfinity;

        /// <summary>재화별 풀을 만들고 미리 채워 둔다.</summary>
        private void Awake()
        {
            pools.Add(ECurrencyType.Gold, CreatePool(goldPrefab));
            pools.Add(ECurrencyType.Essence, CreatePool(essencePrefab));
            Prewarm(pools[ECurrencyType.Gold], goldPrewarm);
            Prewarm(pools[ECurrencyType.Essence], essencePrewarm);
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

        /// <summary>쫓아갈 플레이어를 받고 전투 모드 변경을 구독한다.</summary>
        /// <param name="target">생성된 플레이어</param>
        public void Init(Player target)
        {
            player = target;
            player.OnBattleChanged += HandleBattleChanged;
        }

        /// <summary>전투 모드 구독을 풀고 풀을 정리한다.</summary>
        private void OnDestroy()
        {
            if (player != null)
            {
                player.OnBattleChanged -= HandleBattleChanged;
            }
            foreach (ObjectPool<RewardPickup> pool in pools.Values)
            {
                pool.Dispose();
            }
        }

        /// <summary>기본 보상에 획득량 스탯을 곱하고 골드와 정수를 조각으로 나눠 position에서 뿌린다.</summary>
        /// <param name="position">뿌릴 위치</param>
        /// <param name="gold">획득량 스탯 적용 전 골드</param>
        /// <param name="essence">획득량 스탯 적용 전 정수</param>
        public void Spawn(Vector3 position, double gold, double essence)
        {
            gold *= player.Stats.GetValue(EStatType.GoldGain);
            essence *= player.Stats.GetValue(EStatType.EssenceGain);
            Scatter(ECurrencyType.Gold, gold, PieceCount(gold, goldCountRange, goldCountPerDigit), position);
            Scatter(ECurrencyType.Essence, essence, PieceCount(essence, essenceCountRange, essenceCountPerDigit), position);
        }

        /// <summary>총량의 자릿수에 비례해 조각 수를 정한다.</summary>
        /// <param name="total">총량</param>
        /// <param name="range">조각 수 최소·최대</param>
        /// <param name="perDigit">10배마다 늘어날 조각 수</param>
        /// <returns>조각 수</returns>
        private static int PieceCount(double total, Vector2Int range, float perDigit)
        {
            int count = range.x + Mathf.RoundToInt(perDigit * (float)Math.Log10(Math.Max(total, 1d)));
            return Mathf.Clamp(count, range.x, Mathf.Max(range.x, range.y));
        }

        /// <summary>total을 count 조각으로 나눠 뿌린다.</summary>
        /// <param name="type">재화 종류</param>
        /// <param name="total">총량</param>
        /// <param name="count">조각 수</param>
        /// <param name="position">뿌릴 위치</param>
        private void Scatter(ECurrencyType type, double total, int count, Vector3 position)
        {
            if (total <= 0)
            {
                return;
            }
            for (int i = 0; i < count; i++)
            {
                RewardPickup pickup = pools[type].Get();
                pickup.Launch(type, total / count, position, player.transform, chaseHeight, lifetime);
                active.Add(pickup);
            }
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
            Managers.Player.Currency.Add(pickup.Type, pickup.Amount);
            if (!string.IsNullOrEmpty(collectSfxKey) && Time.time - lastSfxTime >= collectSfxInterval)
            {
                lastSfxTime = Time.time;
                Managers.Audio.PlaySfx(collectSfxKey);
            }
            active.Remove(pickup);
            pools[pickup.Type].Release(pickup);
        }

        /// <summary>파괴의 방을 나가면 날아오던 조각을 모두 즉시 지급한다.</summary>
        /// <param name="battle">전투 모드인지</param>
        private void HandleBattleChanged(bool battle)
        {
            if (battle)
            {
                return;
            }
            for (int i = active.Count - 1; i >= 0; i--)
            {
                Collect(active[i]);
            }
        }
    }
}
