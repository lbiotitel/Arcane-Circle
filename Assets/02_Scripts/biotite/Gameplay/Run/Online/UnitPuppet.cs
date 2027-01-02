using System;
using CastleSystem;
using Combat;
using Skills;
using Stats;
using UnityEngine;

namespace OnlineSystem
{
    // 싸움은 끄고 그림만 켠 병사: 받은 대로 움직이고, 피해 없는 공격과 스킬의 모습만 낸다
    public class UnitPuppet : ISkillUser, ITargetable
    {
        private readonly Unit unit;
        private readonly UnitVisual visual;
        private readonly UnitData data;     // 병사 데이터, 찾지 못했으면 null
        private Vector3 from;               // 지금 장면의 자리, 다음 장면까지 여기서 이어 움직인다
        private float size;
        private EUnitFlags flags;           // 마지막으로 받은 상태, 쓰러질 때 본다

        private readonly VfxPool vfxPool;
        private SkillCaster caster;         // 처음 쏘거나 스킬을 보일 때 만든다
        public StatContainer Stats { get; private set; }   // 빔 길이처럼 보이는 데 쓰는 기본 스탯, 처음 쏠 때 만든다

        public Transform CastPoint => unit.CastPoint;
        public Transform TargetPoint => unit.TargetPoint;
        public Vector3 Position => unit.Position;
        public LayerMask TargetMask => default;   // 아무도 맞히지 않는다
        public bool IsDead { get; private set; }
        public bool IsTargetable => !IsDead;
        public bool IsAirborne => !flags.HasFlag(EUnitFlags.Ground);
        public bool IsLow => flags.HasFlag(EUnitFlags.Ground);

        /// <summary>병사의 싸움과 충돌을 끄고 모습을 입힌다.</summary>
        /// <param name="unit">새로 만든 병사</param>
        /// <param name="data">병사 데이터, 찾지 못했으면 null</param>
        /// <param name="size">크기 배율</param>
        /// <param name="vfxPool">대결이 함께 쓰는 이펙트 보관함</param>
        public UnitPuppet(Unit unit, UnitData data, float size, VfxPool vfxPool)
        {
            this.unit = unit;
            this.data = data;
            this.size = size;
            this.vfxPool = vfxPool;
            visual = unit.GetComponent<UnitVisual>();
            Collider body = unit.GetComponent<Collider>();
            unit.enabled = false;
            body.enabled = false;
            if (data != null) visual.SetLook(data, size);
        }

        #region 받은 대로 보이기

        /// <summary>받은 상태로 맞춘다.</summary>
        /// <param name="state">병사 상태</param>
        /// <param name="position">자리 (월드)</param>
        public void Apply(UnitState state, Vector3 position)
        {
            from = position;
            flags = state.Flags;
            unit.transform.position = position;
            visual.Move(flags.HasFlag(EUnitFlags.Walking), flags.HasFlag(EUnitFlags.FacingLeft) ? Vector3.left : Vector3.right);
            visual.SetOutline(flags.HasFlag(EUnitFlags.RightSide));
            visual.ShowStatus(state.Status.HasValue ? StatusFactory.Get(state.Status.Value) : null);
            if (state.Size != size) visual.Grow(state.Size / size);
            size = state.Size;
            if (flags.HasFlag(EUnitFlags.Attacking)) visual.PlayAttack();
            if (flags.HasFlag(EUnitFlags.Hit)) visual.PlayHit(flags.HasFlag(EUnitFlags.Giant));
        }

        /// <summary>다음 장면 쪽으로 옮긴다.</summary>
        /// <param name="next">다음 장면의 자리 (월드)</param>
        /// <param name="step">다음 장면까지 지난 비율 (0~1)</param>
        public void MoveToward(Vector3 next, float step)
        {
            unit.transform.position = Vector3.Lerp(from, next, step);
        }

        /// <summary>쏘던 것을 치우고 쓰러진다.</summary>
        public void Fall()
        {
            Stop();
            visual.Fall(flags.HasFlag(EUnitFlags.Ground), flags.HasFlag(EUnitFlags.Giant));
        }

        /// <summary>쏘던 것과 함께 바로 사라진다.</summary>
        public void Remove()
        {
            Stop();
            UnityEngine.Object.Destroy(unit.gameObject);
        }

        #endregion

        #region 피해 없이 쏘고 스킬 보이기

        /// <summary>피해 없는 공격을 쏘아 보인다.</summary>
        /// <param name="target">노릴 대상</param>
        public void ShowShot(ITargetable target)
        {
            if (TryPrepare()) caster.FireExtra(target, 0d);
        }

        /// <summary>스킬을 쓰거나 받은 모습만 낸다.</summary>
        /// <param name="skill">스킬</param>
        /// <param name="isHit">받은 쪽인지</param>
        public void ShowSkill(SkillData skill, bool isHit)
        {
            if (!TryPrepare()) return;
            if (isHit) caster.ShowHit(skill);
            else caster.ShowCast(skill);
        }

        /// <summary>시전기가 없으면 만든다.</summary>
        /// <returns>쓸 수 있는지, 쓰러졌거나 데이터가 없으면 거짓</returns>
        private bool TryPrepare()
        {
            if (data == null || IsDead) return false;
            if (caster != null) return true;
            Stats = Unit.PreviewStats(data, Array.Empty<StatModifier>());
            caster = new SkillCaster(this, vfxPool);
            caster.SetBasicAttack(data.Attack);
            caster.BuildIfDirty();
            return true;
        }

        /// <summary>쏜 탄과 스킬의 모습을 움직인다.</summary>
        /// <param name="deltaTime">지난 시간 (초)</param>
        public void Tick(float deltaTime)
        {
            caster?.Tick(deltaTime);
        }

        /// <summary>아무에게도 피해를 주지 않는다.</summary>
        /// <param name="hit">공격이 닿은 적</param>
        /// <returns>늘 거짓</returns>
        public bool CanHit(IDamageable hit)
        {
            return false;
        }

        /// <summary>날아가던 탄을 치우고 더는 노리지 못하게 한다.</summary>
        private void Stop()
        {
            IsDead = true;
            caster?.Dispose();
            Stats?.Dispose();
        }

        #endregion
    }
}
