using System.Collections.Generic;
using Combat;
using NUnit.Framework;
using Stats;
using UnityEngine;
using CastleSystem;

namespace RunSystem.Tests
{
    public class RivalFieldTests
    {
        private const float RADIUS = 5f;      // 찾을 거리 (m)
        private const double UNIT_HP = 10d;   // 병사 체력
        private readonly List<GameObject> created = new List<GameObject>();
        private List<Entity> entities;
        private RivalField field;

        // 빈 진영을 만든다
        [SetUp]
        public void SetUp()
        {
            entities = new List<Entity>();
            field = new RivalField(entities);
        }

        // 만든 병사를 지운다
        [TearDown]
        public void TearDown()
        {
            foreach (GameObject item in created) Object.DestroyImmediate(item);
            created.Clear();
        }

        // 거리 안에서 가장 가까운 병사를 고르고, 모두 멀면 고르지 않는다
        [Test]
        public void FindNearest_ManyRivals_PicksClosestInRadius()
        {
            AddUnit(new Vector3(4f, 0f, 0f), false);
            Unit near = AddUnit(new Vector3(0f, 0f, 2f), false);
            AddUnit(new Vector3(20f, 0f, 0f), false);
            Assert.AreSame(near, field.FindNearest(Vector3.zero, RADIUS, false, false));
            Assert.IsNull(field.FindNearest(Vector3.right * 100f, RADIUS, false, false));
        }

        // 같은 층의 병사만 고르고, 층을 가리지 않으면 더 가까운 다른 층도 고른다
        [Test]
        public void FindNearest_OtherLayer_SkippedUnlessAnyLayer()
        {
            Unit flyer = AddUnit(Vector3.right, true);
            Unit walker = AddUnit(Vector3.right * 3f, false);
            Assert.AreSame(walker, field.FindNearest(Vector3.zero, RADIUS, false, false));
            Assert.AreSame(flyer, field.FindNearest(Vector3.zero, RADIUS, true, false));
            Assert.AreSame(flyer, field.FindNearest(Vector3.zero, RADIUS, false, true));
        }

        // 대지는 높이 뜬 병사를, 대공은 지상 병사를 고르지 않고 끌어내려진 병사는 대지만 고른다
        [Test]
        public void Find_AttackLayer_PicksOnlyReachable()
        {
            const float FLY_TIME = 2f;    // 다 떠오르는 시간 (초)
            const float PULL_TIME = 1f;   // 끌어내릴 시간 (초)
            Unit flyer = AddUnit(Vector3.right, true);
            UnitMover mover = new AirMover(flyer.transform, 0f);
            flyer.SetMover(mover);
            mover.TickHeight(FLY_TIME);
            Assert.IsNull(field.FindNearest(Vector3.zero, RADIUS, false, true, EAttackLayer.Ground));
            Assert.IsNull(field.FindAimed(EAim.Weakest, Vector3.zero, RADIUS, EAttackLayer.Ground));
            Assert.AreSame(flyer, field.FindNearest(Vector3.zero, RADIUS, false, true, EAttackLayer.Air));
            mover.PullDown(PULL_TIME);
            Assert.AreSame(flyer, field.FindNearest(Vector3.zero, RADIUS, false, true, EAttackLayer.Ground));
            Assert.IsNull(field.FindNearest(Vector3.zero, RADIUS, false, true, EAttackLayer.Air));
        }

        // 위치를 모은 뒤 같은 프레임에 쓰러진 병사는 건너뛰고 다음으로 가까운 병사를 고른다
        [Test]
        public void FindNearest_DiedAfterRefresh_PicksNext()
        {
            Unit near = AddUnit(Vector3.right, false);
            Unit far = AddUnit(Vector3.right * 2f, false);
            Assert.AreSame(near, field.FindNearest(Vector3.zero, RADIUS, false, false));
            near.Stats.Decrease(EStatType.Hp, UNIT_HP);
            Assert.AreSame(far, field.FindNearest(Vector3.zero, RADIUS, false, false));
        }

        // 노리기로 정한 대로 약하거나 튼튼한 병사를 고르고, 정한 것이 없으면 고르지 않는다
        [Test]
        public void FindAimed_ByHp_PicksWeakestOrStrongest()
        {
            Unit strong = AddUnit(Vector3.right * 2f, false);
            Unit weak = AddUnit(Vector3.right * 3f, false);
            weak.Stats.Decrease(EStatType.Hp, 1d);
            Assert.AreSame(weak, field.FindAimed(EAim.Weakest, Vector3.zero, RADIUS));
            Assert.AreSame(strong, field.FindAimed(EAim.Strongest, Vector3.zero, RADIUS));
            Assert.IsNull(field.FindAimed(EAim.None, Vector3.zero, RADIUS));
        }

        // 표식이나 도발이 걸린 병사가 반경 안에 있으면 무엇을 노리든 먼저 고른다
        [Test]
        public void FindAimed_Marked_ComesFirst()
        {
            AddUnit(Vector3.right, false).Stats.Decrease(EStatType.Hp, 1d);
            Unit marked = AddUnit(Vector3.right * 4f, false);
            marked.Status.TryAdd(EStatus.Mark, 0d, null);
            Assert.AreSame(marked, field.FindAimed(EAim.Weakest, Vector3.zero, RADIUS));
            Assert.AreSame(marked, field.FindAimed(EAim.None, Vector3.zero, RADIUS));
            Assert.IsNull(field.FindAimed(EAim.None, Vector3.zero, 1f));
        }

        // 맞은 병사 가까이의 다른 병사를 고르고, 반경 밖이면 고르지 않는다
        [Test]
        public void FindOther_NearHit_SkipsHitUnit()
        {
            Unit hit = AddUnit(Vector3.zero, false);
            Unit other = AddUnit(Vector3.right * 2f, false);
            Assert.AreSame(other, field.FindOther(hit, RADIUS));
            Assert.IsNull(field.FindOther(hit, 1f));
        }

        // 겹친 두 병사는 서로 반대쪽으로 같은 만큼 밀려나고, 떨어져 있으면 밀리지 않는다
        [Test]
        public void GetSeparation_Overlapped_PushesApart()
        {
            const float NEAR = 0.2f;   // 몸이 겹치는 거리 (m)
            const float FAR = 3f;      // 몸이 닿지 않는 거리 (m)
            Unit left = AddUnit(Vector3.zero, false);
            Unit right = AddUnit(Vector3.right * NEAR, false);
            Unit alone = AddUnit(Vector3.right * FAR, false);
            Vector3 push = field.GetSeparation(right);
            Assert.Greater(push.x, 0f);
            Assert.AreEqual(-push.x, field.GetSeparation(left).x, 0.001f);
            Assert.AreEqual(Vector3.zero, field.GetSeparation(alone));
        }

        // 좌우로는 떨어진 거리라도 앞뒤로는 화면에서 겹쳐 보여 밀려난다
        [Test]
        public void GetSeparation_DepthNeighbour_NeedsMoreRoom()
        {
            const float DISTANCE = 0.5f;   // 좌우로는 닿지 않고 앞뒤로는 겹쳐 보이는 거리 (m)
            Unit unit = AddUnit(Vector3.zero, false);
            Unit side = AddUnit(Vector3.right * DISTANCE, false);
            Assert.AreEqual(Vector3.zero, field.GetSeparation(unit));
            Unit behind = AddUnit(Vector3.forward * DISTANCE, false);
            Assert.Less(field.GetSeparation(unit).z, 0f);
            Assert.Greater(field.GetSeparation(behind).z, 0f);
            Assert.AreEqual(Vector3.zero, field.GetSeparation(side));
        }

        // 때리러 가는 대상에게서는 밀려나지 않는다
        [Test]
        public void GetSeparation_OwnTarget_Ignored()
        {
            const float NEAR = 0.2f;   // 몸이 겹치는 거리 (m)
            Unit unit = AddUnit(Vector3.zero, false);
            Unit target = AddUnit(Vector3.right * NEAR, false);
            typeof(Unit).GetProperty(nameof(Unit.Target)).SetValue(unit, target);
            Assert.AreEqual(Vector3.zero, field.GetSeparation(unit));
            Assert.Greater(field.GetSeparation(target).x, 0f);
        }

        // 한 점에 겹쳐도 밀려나고, 지상과 공중은 서로 밀지 않는다
        [Test]
        public void GetSeparation_SamePoint_PushesOnlySameLayer()
        {
            Unit walker = AddUnit(Vector3.zero, false);
            Unit flyer = AddUnit(Vector3.zero, true);
            Assert.AreEqual(Vector3.zero, field.GetSeparation(walker));
            AddUnit(Vector3.zero, false);
            Assert.Greater(field.GetSeparation(walker).magnitude, 0f);
            Assert.AreEqual(Vector3.zero, field.GetSeparation(flyer));
        }

        // 체력이 찬 병사를 만들어 진영에 넣는다
        private Unit AddUnit(Vector3 position, bool isFlying)
        {
            GameObject item = new GameObject("Unit");
            created.Add(item);
            item.transform.position = position;
            Unit unit = item.AddComponent<Unit>();
            StatContainer stats = new StatContainer();
            ModifierStat maxHp = new ModifierStat(EStatType.MaxHp, UNIT_HP);
            stats.AddStat(maxHp);
            stats.AddStat(new ResourceStat(EStatType.Hp, maxHp));
            typeof(Entity).GetProperty(nameof(Entity.Stats)).SetValue(unit, stats);
            unit.SetMover(isFlying ? new AirMover(item.transform, 0f) : new GroundMover(item.transform, 0f));
            entities.Add(unit);
            return unit;
        }
    }
}
