using System.Collections.Generic;
using Currencies;
using UnityEngine;
using UnityEngine.Pool;

namespace Breakables
{
    // 보상을 여러 조각으로 나눠 풀에서 뿌리고, 조각이 플레이어에 닿을 때마다 몫을 지급한다
    public class RewardSpawner : MonoBehaviour
    {
        [SerializeField] private RewardPickup goldPrefab;
        [SerializeField, Min(1)] private int goldCount = 5;       // 골드를 나눌 조각 수

        [SerializeField] private RewardPickup essencePrefab;
        [SerializeField, Min(1)] private int essenceCount = 8;    // 정수를 나눌 조각 수

        private readonly Dictionary<ECurrencyType, ObjectPool<RewardPickup>> pools = new Dictionary<ECurrencyType, ObjectPool<RewardPickup>>();
        private readonly List<RewardPickup> active = new List<RewardPickup>();

        [SerializeField, Min(0f)] private float lifetime = 0.8f;  // 흩어진 뒤 쫓기 전까지 머무는 시간
        [SerializeField] private float chaseHeight = 1.2f;   // 플레이어 발밑에서 쫓을 지점까지의 높이
        private Player player;   // 쫓아갈 플레이어, Init으로 받는다

        [SerializeField] private string collectSfxKey = Defines.Resource.Audio.SFX_RESOURCE_GET;   // 조각이 닿을 때 효과음, 비우면 무음

        /// <summary>재화별 풀을 만든다.</summary>
        private void Awake()
        {
            pools.Add(ECurrencyType.Gold, CreatePool(goldPrefab));
            pools.Add(ECurrencyType.Essence, CreatePool(essencePrefab));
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

        /// <summary>골드와 정수를 조각으로 나눠 position에서 뿌린다.</summary>
        /// <param name="position">뿌릴 위치</param>
        /// <param name="gold">줄 골드 총량</param>
        /// <param name="essence">줄 정수 총량</param>
        public void Spawn(Vector3 position, double gold, double essence)
        {
            Scatter(ECurrencyType.Gold, gold, goldCount, position);
            Scatter(ECurrencyType.Essence, essence, essenceCount, position);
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
            if (!string.IsNullOrEmpty(collectSfxKey))
            {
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
