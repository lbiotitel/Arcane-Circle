using System;
using System.Collections.Generic;
using Combat;
using Skills;
using UnityEngine;

namespace CastleSystem
{
    // 진영 하나의 성: 성벽으로 적 병사의 공격을 받고, 성벽의 자리와 진영을 알려 준다 (기물은 모른다)
    public class Castle : Entity
    {
        private readonly CastleWall castleWall = new CastleWall();
        private IReadOnlyList<WallSpot> wallSpots = Array.Empty<WallSpot>();   // 적 병사가 노릴 성벽 앞면의 지점
        public double WallHp { get; set; } = 1d;             // 이번 판 성벽의 최대 체력, 다음에 가득 채울 때 쓴다
        public override double Hp => castleWall.Hp;          // 성벽의 남은 체력, 0이면 대결이 끝난다
        public override double MaxHp => castleWall.MaxHp;
        private double shownHp;             // 마지막으로 알린 체력
        public event Action OnHpChanged;    // 성벽 체력이 바뀜
        public event Action OnHalved;       // 성벽 체력이 이번 대결에서 처음으로 절반이 됨

        public EDuelSide Side { get; private set; }   // 대결에서 맡은 진영
        public float FrontSide { get; set; } = -1f;   // 상대가 있는 쪽 (왼쪽 -1, 오른쪽 1)
        public Vector3 Forward => Vector3.right * FrontSide;   // 상대가 있는 방향

        [SerializeField] private Transform targetPoint;   // 성 전체의 숫자를 띄울 곳, 비우면 성 중심
        public override Transform TargetPoint => targetPoint != null ? targetPoint : transform;

        public VfxPool VfxPool { get; set; }   // 병사와 포탑이 함께 쓸 이펙트 보관함, 대결이 넣어 준다

        public Vector3 FrontEdge => Position + Forward * RoyalWall.HALF;   // 성문 앞, 지상군이 나오는 자리 (땅 높이)

        #region 준비

        /// <summary>대결에서 맡을 진영과 사건을 넣을 줄을 정하고, 성벽이 10% 줄 때마다 알리게 잇는다 (한 번만 부른다).</summary>
        /// <param name="triggerEventQueue">사건 줄</param>
        /// <param name="side">맡은 진영</param>
        public void JoinDuel(TriggerEventQueue triggerEventQueue, EDuelSide side)
        {
            Side = side;
            castleWall.OnStepped += () => triggerEventQueue.Enqueue(new TriggerEvent(ETrigger.HpStep, side, null, Position));
            castleWall.OnHalved += () => OnHalved?.Invoke();
        }

        /// <summary>적 병사가 노릴 성벽의 지점을 바꾼다.</summary>
        /// <param name="spots">성벽 앞면의 지점</param>
        public void SetWall(IReadOnlyList<WallSpot> spots)
        {
            wallSpots = spots;
        }

        /// <summary>대결 전으로 되돌려 성벽을 가득 채운다.</summary>
        public void Refill()
        {
            castleWall.Refill(WallHp);
            NotifyHp();
        }

        /// <summary>남이 계산한 성벽 체력을 보인다.</summary>
        /// <param name="hp">남은 체력</param>
        /// <param name="maxHp">최대 체력</param>
        public void ShowWall(double hp, double maxHp)
        {
            castleWall.Show(hp, maxHp);
        }

        #endregion

        #region 성벽

        /// <summary>바뀐 성벽 체력을 알린다.</summary>
        private void Update()
        {
            NotifyHp();
        }

        /// <summary>성벽 체력이 바뀌었으면 알린다.</summary>
        private void NotifyHp()
        {
            if (Hp == shownHp) return;
            shownHp = Hp;
            OnHpChanged?.Invoke();
        }

        /// <summary>성벽은 병사의 공격에만 깎인다 (포탑과 능력의 폭발은 병사만 맞힌다).</summary>
        /// <param name="context">피해 정보</param>
        public override void TakeDamage(DamageContext context)
        {
            if (context.Attacker is Unit) base.TakeDamage(context);
        }

        /// <summary>성벽의 체력을 깎는다.</summary>
        /// <param name="amount">받은 피해</param>
        protected override void ApplyDamage(double amount)
        {
            castleWall.Lose(amount);
        }

        /// <summary>성벽 앞면에서 가장 가까운 지점을 찾는다.</summary>
        /// <param name="from">찾는 자리</param>
        /// <returns>지점, 성벽이 부서졌거나 없으면 null</returns>
        public WallSpot FindWallSpot(Vector3 from)
        {
            if (!IsTargetable) return null;
            WallSpot nearest = null;
            float nearestSqr = float.PositiveInfinity;
            foreach (WallSpot spot in wallSpots)
            {
                float sqr = (spot.Position - from).sqrMagnitude;
                if (sqr >= nearestSqr) continue;
                nearestSqr = sqr;
                nearest = spot;
            }
            return nearest;
        }

        /// <summary>가장 가까운 성벽 지점이 반경 안인지 확인한다.</summary>
        /// <param name="point">중심 자리</param>
        /// <param name="radius">반경 (m)</param>
        /// <returns>닿는지, 성벽이 부서졌으면 거짓</returns>
        public override bool IsWithin(Vector3 point, float radius)
        {
            WallSpot wallSpot = FindWallSpot(point);
            return wallSpot != null && GetFlatDistance(point, wallSpot.Position) <= radius;
        }

        /// <summary>성벽 안의 자리면 앞면으로 밀어낸다.</summary>
        /// <param name="position">확인할 자리</param>
        /// <returns>성벽 밖의 자리</returns>
        public Vector3 KeepOutside(Vector3 position)
        {
            Vector3 offset = position - Position;
            bool isInside = Mathf.Abs(offset.x) < RoyalWall.HALF && Mathf.Abs(offset.z) < RoyalWall.HALF;
            if (isInside) position.x = FrontEdge.x;
            return position;
        }

        #endregion

        /// <summary>전투원 가운데 성을 찾는다.</summary>
        /// <param name="entities">한 진영의 전투원</param>
        /// <returns>성, 없으면 null</returns>
        public static Castle Find(IReadOnlyList<Entity> entities)
        {
            foreach (Entity entity in entities) if (entity is Castle castle) return castle;
            return null;
        }
    }
}
