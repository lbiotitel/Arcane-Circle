using System;
using System.Collections.Generic;
using Combat;
using Enemies;
using Stats;
using UnityEngine;
using UnityEngine.Pool;
using Random = UnityEngine.Random;

namespace Prototype.Runner
{
    // 흘러간 거리마다 앞쪽에 적 무리를 세우고 배경과 함께 뒤로 밀며, 멀리 갈수록 무리 크기·체력을 키우고, 뒤로 처진 적은 없앤다
    public class RunnerSpawner : MonoBehaviour
    {
        [SerializeField] private RunnerEnemy enemyPrefab;
        [SerializeField] private List<EnemyData> enemies = new List<EnemyData>();

        [SerializeField, Min(1f)] private float spawnStep = 5f;          // 이만큼 걸을 때마다 무리 하나 (m)
        [SerializeField, Min(1f)] private float spawnAhead = 22f;        // 플레이어 앞 이 거리에 세운다 (m)
        [SerializeField, Range(0f, 180f)] private float spawnAngle = 120f;   // 걷는 방향 기준으로 적이 나오는 부채꼴 각도 (도)
        [SerializeField] private float groundHeight = 0f;                    // 적이 서는 땅 높이, 출발점은 마차 위라 따로 둔다 (m)
        [SerializeField, Min(0f)] private float groupSpread = 2f;            // 무리 안에서 흩어지는 반경 (m)
        [SerializeField] private Vector2Int groupSize = new Vector2Int(2, 4);   // 처음 무리 크기 최소·최대
        [SerializeField, Min(0.01f)] private float hpScale = 0.3f;     // 실험용 적 체력 배율 (데이터 값에 곱함)
        [SerializeField, Min(1f)] private float growthDistance = 60f;    // 이만큼 갈 때마다 무리 +1마리·체력 +50%

        [SerializeField, Min(0f)] private float despawnBehind = 8f;      // 플레이어 뒤로 이만큼 처지면 소멸 (m)

        private Player player;
        private Transform origin;   // 출발점, 정면이 걷는 방향
        private RunnerTreadmill treadmill;   // 흘러간 거리와 속도를 주는 배경
        private ObjectPool<RunnerEnemy> pool;
        private readonly List<RunnerEnemy> alive = new List<RunnerEnemy>();
        private float nextSpawn;    // 다음 무리를 세울 거리 (m)

        public float Distance => treadmill.Distance;   // 지금까지 간 거리 (m)
        public float ContactRange { get; set; } = 1.9f;   // 적이 닿아 터지는 거리 (m), 마차 크기에 맞춘다
        public int EnemyLayer => enemyPrefab.gameObject.layer;
        public IReadOnlyList<RunnerEnemy> Alive => alive;

        [SerializeField] private bool oneHpTest = true;   // 시험용: 모든 적(영주 포함)을 체력 1로 세운다 (진행 확인용, 지금 켜 둠)

        public event Action<RunnerEnemy> OnEnemyKilled;   // 죽은 적 (풀에 돌아가기 직전)

        /// <summary>대상·출발점·배경을 받고 풀을 만든 뒤 배경이 흐를 때 적도 함께 밀리게 한다.</summary>
        /// <param name="target">적이 달려들 플레이어</param>
        /// <param name="start">출발점</param>
        /// <param name="road">흘러가는 배경</param>
        public void Init(Player target, Transform start, RunnerTreadmill road)
        {
            player = target;
            origin = start;
            treadmill = road;
            treadmill.OnScrolled += HandleScrolled;
            pool = new ObjectPool<RunnerEnemy>(CreateEnemy, e => e.gameObject.SetActive(true), e => e.gameObject.SetActive(false));
            nextSpawn = spawnAhead;
        }

        /// <summary>앞쪽 거리에 닿은 만큼 무리를 세우고 뒤로 처진 적을 없앤다.</summary>
        private void Update()
        {
            if (player == null || player.IsDead || enemies.Count == 0) return;
            float distance = Distance;
            while (distance + spawnAhead >= nextSpawn)
            {
                SpawnGroup(nextSpawn);
                nextSpawn += spawnStep;
            }
            for (int i = alive.Count - 1; i >= 0; i--)
            {
                if (Along(player.transform.position) - Along(alive[i].transform.position) > despawnBehind) Release(alive[i]);
            }
        }

        /// <summary>배경 구독을 푼다.</summary>
        private void OnDestroy()
        {
            if (treadmill != null) treadmill.OnScrolled -= HandleScrolled;
        }

        /// <summary>배경이 흐른 만큼 살아 있는 적을 뒤로 민다.</summary>
        /// <param name="step">이번 프레임에 흐른 거리 (m)</param>
        private void HandleScrolled(float step)
        {
            Vector3 shift = origin.forward * step;
            foreach (RunnerEnemy enemy in alive) enemy.transform.position -= shift;
        }

        /// <summary>지역이 바뀌면 나올 적 목록을 바꾼다.</summary>
        /// <param name="roster">나올 적</param>
        public void SetRoster(IReadOnlyList<EnemyData> roster)
        {
            enemies.Clear();
            enemies.AddRange(roster);
        }

        /// <summary>살아 있는 적을 모두 거둔다 (거리는 그대로).</summary>
        public void ClearAlive()
        {
            for (int i = alive.Count - 1; i >= 0; i--) Release(alive[i]);
        }

        /// <summary>플레이어 앞에 영주를 세운다 (체력 배율을 걸고 멈춰 서서 때린다).</summary>
        /// <param name="data">영주 데이터</param>
        /// <param name="hpMultiplier">체력 배율</param>
        /// <returns>세운 영주</returns>
        public RunnerEnemy SpawnLord(EnemyData data, float hpMultiplier)
        {
            Vector3 position = player.transform.position + origin.forward * spawnAhead;
            position.y = groundHeight;
            RunnerEnemy lord = pool.Get();
            lord.transform.SetPositionAndRotation(position, Quaternion.LookRotation(-origin.forward));
            lord.Init(data, player, new FloorScale(hpScale * hpMultiplier, 1f, 1f));
            ApplyTestHp(lord);
            lord.SetFollow(origin.forward, 0f, ContactRange);
            lord.SetLord(ContactRange + 3f);
            alive.Add(lord);
            return lord;
        }

        /// <summary>살아 있는 적을 모두 거두고 첫 무리 거리로 되돌린다.</summary>
        public void ResetRun()
        {
            for (int i = alive.Count - 1; i >= 0; i--) Release(alive[i]);
            nextSpawn = spawnAhead;
        }

        /// <summary>거리에 맞는 크기·체력의 무리를 플레이어 앞 부채꼴 안 한 방향에 모아 세운다.</summary>
        /// <param name="along">무리 크기·체력을 정할 거리 (m)</param>
        private void SpawnGroup(float along)
        {
            float level = along / growthDistance;
            int count = Random.Range(groupSize.x, groupSize.y + 1) + (int)level;
            FloorScale scale = new FloorScale(hpScale * (1f + 0.5f * level), 1f, 1f);
            Vector3 playerPosition = player.transform.position;
            float carrySpeed = treadmill.Speed;   // 바닥이 흐르는 만큼 더 빨리 달려야 다가온다
            float angle = Random.Range(-spawnAngle * 0.5f, spawnAngle * 0.5f);
            Vector3 center = playerPosition + Quaternion.AngleAxis(angle, Vector3.up) * origin.forward * spawnAhead;
            center.y = groundHeight;
            for (int i = 0; i < count; i++)
            {
                Vector2 offset = Random.insideUnitCircle * groupSpread;
                Vector3 position = center + new Vector3(offset.x, 0f, offset.y);
                Vector3 toPlayer = playerPosition - position;
                toPlayer.y = 0f;
                RunnerEnemy enemy = pool.Get();
                enemy.transform.SetPositionAndRotation(position, Quaternion.LookRotation(toPlayer));
                enemy.Init(enemies[Random.Range(0, enemies.Count)], player, scale);
                ApplyTestHp(enemy);
                enemy.SetFollow(origin.forward, carrySpeed, ContactRange);
                alive.Add(enemy);
            }
        }

        /// <summary>시험 토글이 켜져 있으면 지금 체력을 1로 깎는다.</summary>
        /// <param name="enemy">막 세운 적</param>
        private void ApplyTestHp(RunnerEnemy enemy)
        {
            if (oneHpTest) enemy.Stats.Decrease(EStatType.Hp, enemy.Stats.GetValue(EStatType.Hp) - 1d);
        }

        /// <summary>적을 만들고 죽음을 구독한다 (풀 전용).</summary>
        /// <returns>만든 적</returns>
        private RunnerEnemy CreateEnemy()
        {
            RunnerEnemy enemy = Instantiate(enemyPrefab, transform);
            enemy.OnDied += HandleDied;
            enemy.OnContact += Release;   // 닿아서 사라진 적도 풀에 돌려보낸다
            return enemy;
        }

        /// <summary>죽은 적을 알리고 풀에 돌려보낸다.</summary>
        /// <param name="entity">죽은 적</param>
        private void HandleDied(Entity entity)
        {
            RunnerEnemy enemy = (RunnerEnemy)entity;
            OnEnemyKilled?.Invoke(enemy);
            Release(enemy);
        }

        /// <summary>목록에서 빼고 풀에 돌려보낸다.</summary>
        /// <param name="enemy">돌려보낼 적</param>
        private void Release(RunnerEnemy enemy)
        {
            alive.Remove(enemy);
            pool.Release(enemy);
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
