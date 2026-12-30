using System.Collections.Generic;
using System.Reflection;
using Combat;
using NUnit.Framework;
using Stats;
using UnityEngine;

namespace Skills.Tests
{
    // 스킬을 쓴 모습이 몸을 따라다니고 제때 사라지는지, 쏜 공격을 한 번만 알리는지 확인한다
    public class SkillCasterTests
    {
        private const float LIFETIME = 1f;   // VFX가 나와 있을 시간 (초)
        private const float HALF = 0.6f;     // 두 번 지나면 VFX가 끝나는 시간 (초)
        private const string VFX_NAME = "SkillCasterTestVfx";

        private readonly List<Object> created = new List<Object>();
        private Dummy self;
        private SkillCaster caster;

        // 시전기를 만든다
        [SetUp]
        public void SetUp()
        {
            self = new Dummy();
            caster = new SkillCaster(self);
        }

        // 만든 오브젝트를 치운다
        [TearDown]
        public void TearDown()
        {
            foreach (GameObject item in FindVfx()) Object.DestroyImmediate(item);
            foreach (Object item in created) Object.DestroyImmediate(item);
            created.Clear();
        }

        // 스킬을 쓴 모습을 쓴 쪽으로 한 번 알린다
        [Test]
        public void ShowCast_NotifiesAsCastOnce()
        {
            List<bool> shown = new List<bool>();
            SkillData skill = NewSkill(true);
            caster.OnSkillShown += (_, isHit) => shown.Add(isHit);
            caster.ShowCast(skill);
            Assert.AreEqual(new List<bool> { false }, shown);
        }

        // 스킬 VFX는 걷는 병사를 따라간다
        [Test]
        public void ShowCast_SelfMoves_FollowsSelf()
        {
            caster.ShowCast(NewSkill(false));
            self.Position = Vector3.right;
            caster.Tick(HALF);
            Assert.AreEqual(Vector3.right, FindVfx()[0].transform.position);
        }

        // 정한 시간이 지나면 사라진다
        [Test]
        public void ShowCast_LifetimeOver_Hides()
        {
            caster.ShowCast(NewSkill(false));
            caster.Tick(HALF);
            Assert.AreEqual(1, FindVfx().Count);
            caster.Tick(HALF);
            Assert.AreEqual(0, FindVfx().Count);
        }

        // 되풀이 VFX는 다시 쓰면 하나가 끊기지 않고 이어진다
        [Test]
        public void ShowCast_LoopingAgain_KeepsOneAlive()
        {
            SkillData skill = NewSkill(true);
            caster.ShowCast(skill);
            caster.Tick(HALF);
            caster.ShowCast(skill);
            caster.Tick(HALF);
            Assert.AreEqual(1, FindVfx().Count);
        }

        // 한 번 터지는 VFX는 나오는 중에 다시 써도 늘어나지 않아, 끝난 뒤 새로 터질 수 있다
        [Test]
        public void ShowCast_OneShotAgain_DoesNotExtend()
        {
            SkillData skill = NewSkill(false);
            caster.ShowCast(skill);
            caster.Tick(HALF);
            caster.ShowCast(skill);
            Assert.AreEqual(1, FindVfx().Count);
            caster.Tick(HALF);
            Assert.AreEqual(0, FindVfx().Count);
        }

        // 쓰러지면 몸에 붙은 VFX도 치운다
        [Test]
        public void Stop_WhileShowing_Hides()
        {
            caster.ShowCast(NewSkill(true));
            caster.Stop();
            Assert.AreEqual(0, FindVfx().Count);
        }

        // VFX가 없는 스킬은 아무것도 내지 않는다
        [Test]
        public void ShowCast_NoVfx_ShowsNothing()
        {
            SkillData skill = ScriptableObject.CreateInstance<SkillData>();
            created.Add(skill);
            caster.ShowCast(skill);
            Assert.AreEqual(0, FindVfx().Count);
        }

        // 스킬을 쓰는 모습은 쏜 공격으로 알리지 않고, 연발은 한 번만 알린다
        [Test]
        public void OnLaunched_Burst_RaisedOnce()
        {
            int count = 0;
            caster.OnLaunched += (target, point) => count++;
            SkillData skill = NewSkill(false);
            SetField(skill.Vfx, "shotCount", 3);
            caster.ShowCast(skill);
            Assert.AreEqual(0, count);
            caster.Launch(new SkillContext(self, skill, 1d, Vector3.right, null));
            caster.Tick(HALF);
            Assert.AreEqual(1, count);
        }

        // 쓰는 모습이 있는 스킬을 만든다
        private SkillData NewSkill(bool isLooping)
        {
            GameObject prefab = new GameObject(VFX_NAME + "Prefab");
            created.Add(prefab);
            ParticleSystem particle = prefab.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = particle.main;
            main.loop = isLooping;
            SkillVfxData vfx = ScriptableObject.CreateInstance<SkillVfxData>();
            SkillData skill = ScriptableObject.CreateInstance<SkillData>();
            created.Add(vfx);
            created.Add(skill);
            SetField(vfx, "prefab", prefab);
            SetField(vfx, "scale", 1f);
            SetField(vfx, "spawnOffset", Vector3.zero);
            SetField(vfx, "lifetime", LIFETIME);
            SetField(skill, "vfx", vfx);
            return skill;
        }

        // 지금 켜져 있는 VFX를 모은다
        private static List<GameObject> FindVfx()
        {
            List<GameObject> found = new List<GameObject>();
            foreach (ParticleSystem particle in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
                if (particle.name == VFX_NAME + "Prefab(Clone)") found.Add(particle.gameObject);
            return found;
        }

        // 비공개 필드를 채운다
        private static void SetField(object target, string name, object value)
        {
            target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
        }

        // 서 있는 자리만 있는 가짜 병사
        private class Dummy : ISkillUser
        {
            public StatContainer Stats => null;
            public Transform CastPoint => null;
            public Vector3 Position { get; set; }
            public LayerMask TargetMask => 0;
            public bool IsDead => false;

            // 무엇이든 맞힐 수 있다
            public bool CanHit(IDamageable hit) => true;
        }
    }
}
