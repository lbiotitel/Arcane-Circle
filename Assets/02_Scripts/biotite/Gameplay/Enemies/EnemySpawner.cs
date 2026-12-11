using System.Collections.Generic;
using Combat;
using Currencies;
using GameEvents;
using Stats;
using UnityEngine;
using UnityEngine.Pool;

namespace Enemies
{
    // 전투 중 플레이어가 지도 노드에 도착하면 그 앞에 단계 적 무리(배틀마다 확률로 프리즘 1마리) 또는 보스를 세우고, 모두 사라지면 전투 종료를 알린다
    public class EnemySpawner : MonoBehaviour
    {
        private const float BLOOD_HEIGHT = 0.5f;   // 처치 피를 터뜨릴 발 위 높이 (m)

        private EnemyData stageData;          // 지금 세울 적, ApplyStage로 받는다
        private double stageEssence;          // 지금 단계 적의 기본 정수 보상

        [SerializeField] private Vector3[] formation =
        {
            new Vector3(0f, 0f, 0f),
            new Vector3(-1.6f, 0f, 1.2f), new Vector3(1.6f, 0f, 1.2f),
            new Vector3(-0.8f, 0f, 2.6f), new Vector3(0.8f, 0f, 2.6f),
        };   // 적을 세울 자리 (자기 기준, +z가 카메라에서 먼 쪽), 자리 수가 곧 적 수
        [SerializeField, Min(0f)] private float enemyDistance = 7.5f;   // 도착한 플레이어 앞으로 무리 중심까지 거리 (m)
        private readonly Dictionary<string, ObjectPool<Enemy>> pools = new Dictionary<string, ObjectPool<Enemy>>();   // 프리팹 주소 → 풀 (일반·프리즘·보스)
        private readonly Dictionary<Enemy, ObjectPool<Enemy>> owners = new Dictionary<Enemy, ObjectPool<Enemy>>();    // 적 → 돌려보낼 풀
        private readonly List<Enemy> alive = new List<Enemy>();

        [SerializeField] private DamageTextSpawner damageText;
        [SerializeField] private string hitSfxKey = Defines.Resource.Audio.SFX_HIT;   // 맞을 때 효과음, 비우면 무음
        [SerializeField] private RewardSpawner rewardSpawner;

        private ParticleSystem bloodPrefab;   // 처치 때 터뜨릴 피 파티클, 처음 쓸 때 어드레서블에서 받는다
        private ObjectPool<ParticleSystem> bloodPool;
        private readonly List<(ParticleSystem fx, float remaining)> bloods = new List<(ParticleSystem fx, float remaining)>();   // 재생 중인 피와 반납까지 남은 시간

        [SerializeField] private TargetHpUI hpUI;   // 보스 체력 표시, 비우면 표시 안 함

        private Player player;         // 확률 스탯을 읽을 플레이어, Init으로 받는다
        private EventManager events;   // 구독한 이벤트 매니저 (해제할 때 Managers 없이도 쓰려고 보관)
        private bool active;           // 전투 모드라 적을 세워 둘지

        private Enemy boss;       // 싸우는 중인 보스, 없으면 null
        private bool nextBoss;    // 다음 도착 때 보스를 세울지

        public bool IsActive => active;
        public bool IsBossFight => boss != null;

        #region 공통

        /// <summary>플레이어를 받고 전투 모드 여부를 맞춘다.</summary>
        /// <param name="target">생성된 플레이어</param>
        public void Init(Player target)
        {
            player = target;
            SetActive(player != null && player.IsBattle);
        }

        /// <summary>전투 모드 변경·플레이어 도착 이벤트를 구독한다.</summary>
        private void OnEnable()
        {
            events = Managers.Event;
            events.Subscribe<BattleModeChangedEvent>(HandleBattleModeChanged);
            events.Subscribe<PlayerArrivedEvent>(HandlePlayerArrived);
        }

        /// <summary>이벤트 구독을 해제한다.</summary>
        private void OnDisable()
        {
            events?.Unsubscribe<BattleModeChangedEvent>(HandleBattleModeChanged);
            events?.Unsubscribe<PlayerArrivedEvent>(HandlePlayerArrived);
            events = null;
        }

        /// <summary>풀을 정리한다.</summary>
        private void OnDestroy()
        {
            foreach (ObjectPool<Enemy> pool in pools.Values) pool.Dispose();
            bloodPool?.Dispose();
        }

        /// <summary>다 터진 피를 풀에 돌려준다.</summary>
        private void Update()
        {
            TickBlood(Time.deltaTime);
        }

        /// <summary>전투 모드를 따라가고, 전투가 끝나면 거둔다.</summary>
        /// <param name="e">전투 모드 변경 이벤트</param>
        private void HandleBattleModeChanged(BattleModeChangedEvent e)
        {
            SetActive(e.IsBattle);
        }

        /// <summary>전투 중인지 기록하고, 끄면 모든 적을 보상 없이 거둔다 (적은 플레이어가 노드에 도착할 때 세운다).</summary>
        /// <param name="value">전투 중인지</param>
        private void SetActive(bool value)
        {
            active = value;
            if (!active) ReleaseAll();
        }

        /// <summary>다음 도착 때 일반 무리 대신 보스를 세울지 정한다.</summary>
        /// <param name="value">보스를 세울지</param>
        public void SetNextBoss(bool value)
        {
            nextBoss = value;
        }

        /// <summary>전투 중이면 도착한 플레이어 앞으로 옮겨 가 보스나 일반 무리를 세운다.</summary>
        /// <param name="e">플레이어 도착 이벤트</param>
        private void HandlePlayerArrived(PlayerArrivedEvent e)
        {
            if (!active) return;
            transform.SetPositionAndRotation(e.Position + e.Rotation * Vector3.forward * enemyDistance, e.Rotation);
            ReleaseAll();
            if (nextBoss) StartBoss();
            else FillFormation();
            nextBoss = false;
        }

        /// <summary>다음에 세울 적을 바꾸고 모든 적을 거둔다.</summary>
        /// <param name="data">세울 적 데이터</param>
        /// <param name="essenceReward">그 적의 기본 정수 보상</param>
        public void ApplyStage(EnemyData data, double essenceReward)
        {
            stageData = data;
            stageEssence = essenceReward;
            ReleaseAll();
        }

        /// <summary>살아 있는 적을 모두 보상 없이 풀로 돌려보낸다.</summary>
        private void ReleaseAll()
        {
            for (int i = alive.Count - 1; i >= 0; i--) Release(alive[i]);
            RefreshTopHp();
        }

        /// <summary>적 하나를 목록에서 빼고 풀로 돌려보낸다.</summary>
        /// <param name="obj">거둘 적</param>
        private void Release(Enemy obj)
        {
            alive.Remove(obj);
            if (obj == boss) boss = null;
            owners[obj].Release(obj);
        }

        /// <summary>보스전이 아니고 남은 적이 없으면 대형 자리마다 적을 세운다. 프리즘 확률은 배틀마다 한 번만 굴려 맞으면 무작위 한 자리만 프리즘이 된다.</summary>
        private void FillFormation()
        {
            if (boss != null || alive.Count > 0 || stageData == null) return;   // 보스전 중에는 보스만, 남은 적이 있으면 그대로 둔다
            bool hasPrism = player != null && UnityEngine.Random.value < player.Stats.GetValue(EStatType.PrismChance);
            int prismSlot = hasPrism ? UnityEngine.Random.Range(0, formation.Length) : -1;
            for (int i = 0; i < formation.Length; i++)
            {
                string key = i == prismSlot ? Defines.Resource.Prefab.SPRITE_PRISM_ENEMY : Defines.Resource.Prefab.SPRITE_ENEMY;
                Spawn(key, FormationPoint(i));
            }
        }

        /// <summary>대형의 i번째 자리를 자기 방향 기준으로 월드 위치로 바꾼다.</summary>
        /// <param name="index">자리 번호</param>
        /// <returns>월드 위치</returns>
        private Vector3 FormationPoint(int index)
        {
            return transform.position + transform.rotation * formation[index];
        }

        /// <summary>그 종류의 풀에서 지금 단계 적을 꺼내 그 자리에 멈춰 세우고 플레이어를 공격 대상으로 준다.</summary>
        /// <param name="prefabKey">적 종류의 프리팹 주소</param>
        /// <param name="position">세울 월드 위치</param>
        /// <returns>세운 적</returns>
        private Enemy Spawn(string prefabKey, Vector3 position)
        {
            Enemy obj = GetPool(prefabKey).Get();
            obj.transform.SetPositionAndRotation(position, Quaternion.identity);
            obj.Init(stageData, player);
            if (obj.TryGetComponent(out WanderMover mover)) mover.enabled = false;   // 제자리에 선 채로 움직이지 않는다
            alive.Add(obj);
            return obj;
        }

        /// <summary>프리팹 주소의 풀을 돌려준다. 없으면 어드레서블에서 프리팹을 받아 만든다.</summary>
        /// <param name="prefabKey">적 프리팹 주소</param>
        /// <returns>그 종류의 풀</returns>
        private ObjectPool<Enemy> GetPool(string prefabKey)
        {
            if (pools.TryGetValue(prefabKey, out ObjectPool<Enemy> pool)) return pool;
            Enemy prefab = Managers.Resource.Get<GameObject>(prefabKey).GetComponent<Enemy>();
            ObjectPool<Enemy> created = null;
            created = new ObjectPool<Enemy>(
                () => CreateObject(prefab, created),
                obj => obj.gameObject.SetActive(true),
                obj => obj.gameObject.SetActive(false),
                obj => { if (obj != null) Destroy(obj.gameObject); });
            pools.Add(prefabKey, created);
            return created;
        }

        /// <summary>적 프리팹을 이 스포너 아래에 만들고 돌아갈 풀을 기억한 뒤 이벤트를 연결한다.</summary>
        /// <param name="prefab">만들 적 프리팹</param>
        /// <param name="pool">이 적이 돌아갈 풀</param>
        /// <returns>만든 적</returns>
        private Enemy CreateObject(Enemy prefab, ObjectPool<Enemy> pool)
        {
            Enemy obj = Instantiate(prefab, transform);
            owners[obj] = pool;
            obj.OnDamaged += HandleDamaged;
            obj.OnDied += HandleBroken;
            return obj;
        }

        /// <summary>보스면 위쪽 체력 막대를 갱신하고 데미지 숫자와 피격음을 낸다.</summary>
        /// <param name="entity">맞은 적</param>
        /// <param name="result">피해 결과</param>
        private void HandleDamaged(Entity entity, DamageResult result)
        {
            Enemy obj = (Enemy)entity;
            if (hpUI != null && obj == boss) hpUI.SetHp(obj.Hp, obj.MaxHp);
            if (damageText != null) damageText.Show(obj.TargetPoint.position, result);
            if (!string.IsNullOrEmpty(hitSfxKey)) Managers.Audio.PlaySfx(hitSfxKey);
        }

        /// <summary>부서진 적을 보스·일반으로 나눠 처리한다.</summary>
        /// <param name="entity">부서진 적</param>
        private void HandleBroken(Entity entity)
        {
            Enemy obj = (Enemy)entity;
            if (!alive.Contains(obj)) return;   // 이미 거둔 적이 늦게 알려 오면 무시
            if (obj == boss) HandleBossBroken(obj);
            else HandleNormalBroken(obj);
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

        /// <summary>적을 거두고 위쪽 체력 막대를 맞춘다.</summary>
        /// <param name="obj">거둘 적</param>
        private void ReleaseAndRefresh(Enemy obj)
        {
            Release(obj);
            RefreshTopHp();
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

        /// <summary>파괴를 기록하고 보상(프리즘이면 배율·티켓)을 준 뒤 거둔다 (다시 채우지 않음). 마지막 적이면 전투 종료를 알린다.</summary>
        /// <param name="obj">부서진 적</param>
        private void HandleNormalBroken(Enemy obj)
        {
            events?.Publish(new EnemyKilledEvent { Id = obj.Data.Id, IsPrism = obj.IsPrism });
            PlayBreak(obj, obj.RewardMultiplier);
            if (obj.IsPrism && player != null && UnityEngine.Random.value < player.Stats.GetValue(EStatType.TicketChance)) Managers.Player.Currency.Add(ECurrencyType.Ticket, 1d);
            ReleaseAndRefresh(obj);
            if (alive.Count == 0) events?.Publish(new BattleClearedEvent { IsBoss = false });
        }

        #endregion

        #region 보스

        /// <summary>남은 적을 보상 없이 거두고 자기 위치에 움직이지 않는 보스만 세운다.</summary>
        private void StartBoss()
        {
            ReleaseAll();
            boss = Spawn(Defines.Resource.Prefab.SPRITE_BOSS_ENEMY, transform.position);
            RefreshTopHp();
        }

        /// <summary>보상·티켓을 주고 거둔 뒤 보스 처치와 전투 종료를 알린다 (보스 처치 알림을 받아 단계가 바뀔 수 있어 마지막에 보낸다).</summary>
        /// <param name="obj">부서진 보스</param>
        private void HandleBossBroken(Enemy obj)
        {
            string id = obj.Data.Id;
            PlayBreak(obj, obj.RewardMultiplier);
            Managers.Player.Currency.Add(ECurrencyType.Ticket, 1d);
            ReleaseAndRefresh(obj);
            events?.Publish(new BossDefeatedEvent { Id = id });
            events?.Publish(new BattleClearedEvent { IsBoss = true });
        }

        #endregion
    }
}
