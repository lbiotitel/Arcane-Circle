using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Prototype.Runner
{
    // 적이 죽으면 확률로 장비를 등급 확률에 따라 골라 길 가운데 앞쪽에 놓고, 플레이어가 지나가면 줍기를 알린다
    public class EquipmentDropper : MonoBehaviour
    {
        private const float PICK_DISTANCE = 1f;   // 이 거리 안을 지나가면 줍는다 (m)

        [SerializeField] private EquipmentPickup pickupPrefab;
        [SerializeField] private List<EquipmentData> equipments = new List<EquipmentData>();

        [SerializeField, Range(0f, 1f)] private float dropChance = 0.08f;
        [SerializeField] private float[] gradeWeights = { 70f, 22f, 6.5f, 1.5f };   // 노말·레어·유니크·레전드 (상점 확률과 같음)

        [SerializeField, Min(0f)] private float minAhead = 3f;        // 플레이어 앞 최소 이만큼에 놓는다 (m)
        [SerializeField, Min(0f)] private float despawnBehind = 4f;   // 지나쳐 이만큼 멀어지면 없앤다 (m)

        private Player player;
        private Transform origin;
        private RunnerTreadmill treadmill;   // 흐를 때 놓인 장비도 함께 민다
        private readonly List<EquipmentPickup> pickups = new List<EquipmentPickup>();

        public event Action<EquipmentData> OnPickedUp;

        /// <summary>플레이어·출발점·배경을 받고 배경이 흐를 때 장비도 함께 밀리게 한다.</summary>
        /// <param name="target">줍는 플레이어</param>
        /// <param name="start">출발점</param>
        /// <param name="road">흘러가는 배경</param>
        public void Init(Player target, Transform start, RunnerTreadmill road)
        {
            player = target;
            origin = start;
            treadmill = road;
            treadmill.OnScrolled += HandleScrolled;
        }

        /// <summary>배경 구독을 푼다.</summary>
        private void OnDestroy()
        {
            if (treadmill != null) treadmill.OnScrolled -= HandleScrolled;
        }

        /// <summary>배경이 흐른 만큼 놓인 장비를 뒤로 민다.</summary>
        /// <param name="step">이번 프레임에 흐른 거리 (m)</param>
        private void HandleScrolled(float step)
        {
            Vector3 shift = origin.forward * step;
            foreach (EquipmentPickup pickup in pickups) pickup.transform.position -= shift;
        }

        /// <summary>확률에 걸리면 장비를 골라 죽은 자리(플레이어보다 가까우면 앞쪽) 길 가운데에 놓는다.</summary>
        /// <param name="position">적이 죽은 위치</param>
        public void TryDrop(Vector3 position)
        {
            if (Random.value > dropChance) return;
            EquipmentData data = PickRandom();
            if (data == null) return;
            float along = Mathf.Max(Along(position), Along(player.transform.position) + minAhead);
            EquipmentPickup pickup = Instantiate(pickupPrefab, origin.position + origin.forward * along, Quaternion.identity, transform);
            pickup.Init(data);
            pickups.Add(pickup);
        }

        /// <summary>지나간 장비는 줍기를 알리고, 멀어진 장비는 없앤다 (한 프레임에 하나만 줍는다).</summary>
        private void Update()
        {
            if (player == null || player.IsDead) return;
            float playerAlong = Along(player.transform.position);
            for (int i = pickups.Count - 1; i >= 0; i--)
            {
                EquipmentPickup pickup = pickups[i];
                float gap = Along(pickup.transform.position) - playerAlong;
                if (gap > PICK_DISTANCE) continue;
                pickups.RemoveAt(i);
                Destroy(pickup.gameObject);
                if (gap < -despawnBehind) continue;
                OnPickedUp?.Invoke(pickup.Data);
                return;
            }
        }

        /// <summary>놓인 장비를 모두 없앤다.</summary>
        public void ResetRun()
        {
            foreach (EquipmentPickup pickup in pickups) Destroy(pickup.gameObject);
            pickups.Clear();
        }

        /// <summary>등급 가중치로 등급을 뽑고 그 등급 장비 중 하나를 고른다 (없으면 전체에서).</summary>
        /// <returns>고른 장비, 목록이 비었으면 null</returns>
        private EquipmentData PickRandom()
        {
            if (equipments.Count == 0) return null;
            float roll = Random.value * gradeWeights.Sum();
            int grade = 0;
            while (grade < gradeWeights.Length - 1 && roll >= gradeWeights[grade]) roll -= gradeWeights[grade++];
            List<EquipmentData> candidates = equipments.Where(e => (int)e.Grade == grade).ToList();
            if (candidates.Count == 0) candidates = equipments;
            return candidates[Random.Range(0, candidates.Count)];
        }

        /// <summary>출발점에서 걷는 방향으로 잰 거리를 구한다.</summary>
        /// <param name="position">잴 위치</param>
        /// <returns>거리 (m)</returns>
        private float Along(Vector3 position)
        {
            return Vector3.Dot(position - origin.position, origin.forward);
        }
    }
}
