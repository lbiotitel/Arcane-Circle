using System.Collections.Generic;
using System.Reflection;
using Combat;
using NUnit.Framework;
using Stats;
using UnityEngine;

namespace Skills.Tests
{
    // 투사체가 어디로 날아가 끝나는지 확인한다
    public class ProjectileTests
    {
        private const float RANGE = 30f;     // 사거리 (m)
        private const float DURATION = 0.5f;   // 날아가는 시간 (초)
        private static readonly Vector3 AimPoint = new Vector3(3f, 0f, 0f);   // 노린 자리

        private readonly List<Object> created = new List<Object>();

        // 만든 오브젝트를 치운다
        [TearDown]
        public void TearDown()
        {
            foreach (Object item in created) Object.DestroyImmediate(item);
            created.Clear();
        }

        // 쏘기 전에 대상이 죽었으면 사거리 끝이 아니라 노린 자리에서 끝난다
        [Test]
        public void Tick_TargetDeadBeforeShot_EndsAtAimPoint()
        {
            Projectile projectile = Shoot(new Dummy { IsTargetable = false });
            projectile.Tick(DURATION, new List<IDamageable>(), new List<Vector3>());
            Vector3 position = projectile.Instance.transform.position;
            Assert.AreEqual(AimPoint.x, position.x, 0.001f);
            Assert.AreEqual(AimPoint.z, position.z, 0.001f);
        }

        // 날아가는 도중 대상이 죽으면 마지막 자리에서 끝난다
        [Test]
        public void Tick_TargetDiesMidFlight_EndsAtLastPosition()
        {
            Dummy target = new Dummy { IsTargetable = true, TargetPoint = NewObject().transform };
            target.TargetPoint.position = AimPoint;
            Projectile projectile = Shoot(target);
            projectile.Tick(DURATION * 0.5f, new List<IDamageable>(), new List<Vector3>());
            target.IsTargetable = false;
            projectile.Tick(DURATION * 0.5f, new List<IDamageable>(), new List<Vector3>());
            Assert.AreEqual(AimPoint, projectile.Instance.transform.position);
        }

        // 그 대상을 노린 직선 투사체를 쏜다
        private Projectile Shoot(ITargetable target)
        {
            SkillVfxData vfx = ScriptableObject.CreateInstance<SkillVfxData>();
            SkillData skill = ScriptableObject.CreateInstance<SkillData>();
            created.Add(vfx);
            created.Add(skill);
            SetField(vfx, "motionType", ESkillMotionType.Straight);
            SetField(vfx, "spawnOrigin", ESpawnOrigin.Self);
            SetField(vfx, "range", RANGE);
            SetField(vfx, "duration", DURATION);
            SetField(skill, "vfx", vfx);
            return new Projectile(new SkillContext(new Dummy(), skill, 1d, AimPoint, target), NewObject(), null, 0, float.MaxValue);
        }

        // 테스트가 끝나면 치울 오브젝트를 만든다
        private GameObject NewObject()
        {
            GameObject item = new GameObject("ProjectileTest");
            created.Add(item);
            return item;
        }

        // 상속받은 것까지 찾아 비공개 필드를 채운다
        private static void SetField(object target, string name, object value)
        {
            FieldInfo field = null;
            for (System.Type type = target.GetType(); field == null; type = type.BaseType) field = type.GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);
            field.SetValue(target, value);
        }

        // 원점에서 쏘거나 맞는 가짜 개체
        private class Dummy : ISkillUser, ITargetable
        {
            public StatContainer Stats => null;
            public Transform CastPoint => null;
            public Vector3 Position => Vector3.zero;
            public LayerMask TargetMask => 0;
            public bool IsDead => false;
            public Transform TargetPoint { get; set; }
            public bool IsTargetable { get; set; }
            public bool IsAirborne => false;
            public bool IsLow => true;

            // 무엇이든 맞힐 수 있다
            public bool CanHit(IDamageable hit) => true;
        }
    }
}
