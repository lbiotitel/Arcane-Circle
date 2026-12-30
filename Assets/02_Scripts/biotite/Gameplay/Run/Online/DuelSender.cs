using System;
using System.Collections.Generic;
using System.Linq;
using CastleSystem;
using Combat;
using RunSystem;
using Skills;
using UnityEngine;

namespace OnlineSystem
{
    // 계산하는 쪽에서만 켜진다: 내가 계산하는 대결을 일정한 간격으로 떠서 보낸다 (받는 쪽은 DuelReplica)
    public class DuelSender : MonoBehaviour
    {
        // 번호를 붙여 지켜보는 병사
        private class Tracked
        {
            public ushort id;
            public bool isAttacking;   // 지난 장면 뒤로 때렸는지
            public bool isHit;         // 지난 장면 뒤로 맞았는지
        }

        private const float FRAME_GAP = 0.1f;   // 장면을 보내는 간격 (초)

        [SerializeField] private DuelController duel;   // 내가 계산하는 대결
        private OnlineLobby lobby;
        private float waited;   // 마지막으로 보내고 지난 시간 (초)

        private readonly Dictionary<Unit, Tracked> trackeds = new Dictionary<Unit, Tracked>();
        private ushort nextId;

        private readonly List<(ShotState shot, float time)> shots = new List<(ShotState shot, float time)>();       // 지난 장면 뒤로 쏜 공격과 그 시각
        private readonly List<(BlastState blast, float time)> blasts = new List<(BlastState blast, float time)>();   // 지난 장면 뒤로 터진 폭발과 그 시각
        private readonly List<(SkillState state, SkillData skill, float time)> skills = new List<(SkillState state, SkillData skill, float time)>();   // 지난 장면 뒤로 스킬을 쓰거나 받은 모습과 그 시각
        private readonly List<StatusData> actives = new List<StatusData>();   // 기물 하나에 걸린 상태이상, 기물마다 다시 채운다
        private readonly List<Action> stopListenings = new List<Action>();   // 끝날 때 풀 포탑 구독

        /// <summary>새 대결을 보내기 시작한다.</summary>
        /// <param name="lobby">보낼 방</param>
        public void Begin(OnlineLobby lobby)
        {
            this.lobby = lobby;
            End();
            trackeds.Clear();
            nextId = 0;
            waited = FRAME_GAP;
            enabled = true;
            ListenCastle(duel.PlayerCastleController, false);
            ListenCastle(duel.EnemyCastleController, true);
        }

        /// <summary>그만 보내고 포탑과 폭발을 그만 듣는다.</summary>
        public void End()
        {
            enabled = false;
            foreach (Action stopListening in stopListenings) stopListening();
            stopListenings.Clear();
            shots.Clear();
            blasts.Clear();
            skills.Clear();
        }

        /// <summary>간격이 지났고 보는 사람이 있으면 지금 장면을 보낸다.</summary>
        private void Update()
        {
            waited += Time.unscaledDeltaTime;
            if (waited < FRAME_GAP) return;
            waited = 0f;
            if (lobby.NeedsFrames()) lobby.SendFrame(Capture());
            shots.Clear();
            blasts.Clear();
            skills.Clear();
        }

        #region 발사와 폭발 듣기

        /// <summary>한 성의 포탑 발사와 능력 폭발을 듣기 시작한다.</summary>
        /// <param name="castleController">성</param>
        /// <param name="isRightSide">오른쪽 성인지</param>
        private void ListenCastle(CastleController castleController, bool isRightSide)
        {
            castleController.OnBlasted += AddBlast;
            stopListenings.Add(() => castleController.OnBlasted -= AddBlast);
            foreach (PartBody body in castleController.Bodies)
            {
                if (body.PartAction is not Turret turret) continue;
                ShotState shot = new ShotState { IsTurret = true, IsRightSide = isRightSide, Shooter = PieceCell.ToNumber(body.Part) };
                Action<ITargetable, Vector3> handler = (target, aim) => AddShot(shot, target, aim);
                SkillCaster caster = turret.Caster;
                caster.OnLaunched += handler;
                stopListenings.Add(() => caster.OnLaunched -= handler);
            }
        }

        /// <summary>쏜 공격에 노린 곳을 적어 다음 장면에 넣는다.</summary>
        /// <param name="shot">쏜 쪽이 적힌 발사</param>
        /// <param name="target">노린 대상</param>
        /// <param name="aim">노린 자리 (월드)</param>
        private void AddShot(ShotState shot, ITargetable target, Vector3 aim)
        {
            if (target is Unit unit)
            {
                shot.HasTarget = true;
                shot.Target = Find(unit).id;
            }
            else shot.Aim = (target != null ? target.TargetPoint.position : aim) - duel.Center;
            shots.Add((shot, Time.unscaledTime));
        }

        /// <summary>병사가 스킬을 쓰거나 받은 모습을 다음 장면에 넣는다.</summary>
        /// <param name="unit">병사 번호</param>
        /// <param name="skill">스킬</param>
        /// <param name="isHit">받은 쪽인지</param>
        private void AddSkill(ushort unit, SkillData skill, bool isHit)
        {
            skills.Add((new SkillState { Unit = unit, IsHit = isHit }, skill, Time.unscaledTime));
        }

        /// <summary>능력의 폭발을 다음 장면에 넣는다.</summary>
        /// <param name="prefab">폭발 프리팹</param>
        /// <param name="scale">크기 배율</param>
        /// <param name="point">터진 자리 (월드)</param>
        private void AddBlast(GameObject prefab, float scale, Vector3 point)
        {
            blasts.Add((new BlastState { Look = prefab.name, Size = scale, Position = point - duel.Center }, Time.unscaledTime));
        }

        #endregion

        #region 장면 뜨기

        /// <summary>지금 장면을 뜬다.</summary>
        /// <returns>장면</returns>
        private DuelFrame Capture()
        {
            DuelFrame frame = new DuelFrame
            {
                Time = Time.unscaledTime,
                IsFighting = duel.IsFighting,
                Clock = duel.Clock,
                LeftHp = (float)duel.PlayerCastle.Hp,
                LeftMaxHp = (float)duel.PlayerCastle.MaxHp,
                RightHp = (float)duel.EnemyCastle.Hp,
                RightMaxHp = (float)duel.EnemyCastle.MaxHp
            };
            foreach (Unit gone in trackeds.Keys.Where(unit => unit == null || unit.IsDead).ToList()) trackeds.Remove(gone);
            AddUnits(frame, duel.PlayerCastleController.Army);
            AddUnits(frame, duel.EnemyCastleController.Army);
            AddPieceStatuses(frame, duel.PlayerCastleController, false);
            AddPieceStatuses(frame, duel.EnemyCastleController, true);
            foreach ((ShotState shot, float time) in shots)
            {
                ShotState sent = shot;
                sent.Lead = frame.Time - time;
                frame.Shots.Add(sent);
            }
            foreach ((SkillState state, SkillData skill, float time) in skills)
            {
                SkillState sent = state;
                sent.Lead = frame.Time - time;
                sent.Look = FindLook(frame.Looks, skill.name);
                frame.Skills.Add(sent);
            }
            foreach ((BlastState blast, float time) in blasts)
            {
                BlastState sent = blast;
                sent.Lead = frame.Time - time;
                frame.Blasts.Add(sent);
            }
            return frame;
        }

        /// <summary>한 성의 살아 있는 병사를 장면에 넣는다.</summary>
        /// <param name="frame">장면</param>
        /// <param name="army">부대</param>
        private void AddUnits(DuelFrame frame, UnitArmy army)
        {
            foreach (Unit unit in army.Alive)
            {
                if (unit == null || unit.IsDead) continue;
                Tracked tracked = Find(unit);
                StatusData status = unit.Status.FindTop();
                frame.Units.Add(new UnitState
                {
                    Id = tracked.id,
                    Look = FindLook(frame.Looks, unit.Data.name),
                    Size = unit.Size,
                    Position = unit.Position - duel.Center,
                    Flags = CollectFlags(unit, tracked),
                    Status = status != null ? status.Type : (EStatus?)null
                });
                tracked.isAttacking = false;
                tracked.isHit = false;
            }
        }

        /// <summary>한 성의 기물에 걸린 상태이상 중 파티클이 있는 것을 장면에 넣는다.</summary>
        /// <param name="frame">장면</param>
        /// <param name="castleController">성</param>
        /// <param name="isRightSide">오른쪽 성인지</param>
        private void AddPieceStatuses(DuelFrame frame, CastleController castleController, bool isRightSide)
        {
            foreach (PartBody body in castleController.Bodies)
            {
                body.Status.CollectActive(actives);
                foreach (StatusData data in actives)
                {
                    if (data.VfxPrefab == null) continue;
                    frame.PieceStatuses.Add(new PieceStatusState { Cell = PieceCell.ToNumber(body.Part), IsRightSide = isRightSide, Status = data.Type });
                }
            }
        }

        /// <summary>지켜보는 병사를 찾고, 처음 봤으면 지켜보기 시작한다.</summary>
        /// <param name="unit">병사</param>
        /// <returns>지켜보는 병사</returns>
        private Tracked Find(Unit unit)
        {
            return trackeds.TryGetValue(unit, out Tracked tracked) ? tracked : Track(unit);
        }

        /// <summary>처음 본 병사에 번호를 붙이고 쏘고 때리고 맞고 스킬 쓰는 것을 듣는다 (병사가 사라지면 구독도 함께 사라진다).</summary>
        /// <param name="unit">병사</param>
        /// <returns>지켜볼 병사</returns>
        private Tracked Track(Unit unit)
        {
            Tracked tracked = new Tracked { id = nextId++ };
            unit.OnAttacked += () => tracked.isAttacking = true;
            unit.OnDamaged += (_, _) => tracked.isHit = true;
            unit.Caster.OnLaunched += (target, aim) => AddShot(new ShotState { Shooter = tracked.id }, target, aim);
            unit.Caster.OnSkillShown += (skill, isHit) => AddSkill(tracked.id, skill, isHit);
            trackeds.Add(unit, tracked);
            return tracked;
        }

        /// <summary>모습 이름의 번호를 찾고 없으면 넣는다.</summary>
        /// <param name="looks">모습 이름 목록</param>
        /// <param name="look">이름</param>
        /// <returns>번호</returns>
        private static byte FindLook(List<string> looks, string look)
        {
            int index = looks.IndexOf(look);
            if (index >= 0) return (byte)index;
            looks.Add(look);
            return (byte)(looks.Count - 1);
        }

        /// <summary>병사가 하는 일을 모은다.</summary>
        /// <param name="unit">병사</param>
        /// <param name="tracked">지켜본 것</param>
        /// <returns>하는 일</returns>
        private static EUnitFlags CollectFlags(Unit unit, Tracked tracked)
        {
            EUnitFlags flags = EUnitFlags.None;
            if (unit.IsWalking) flags |= EUnitFlags.Walking;
            if (unit.Facing.x < 0f) flags |= EUnitFlags.FacingLeft;
            if (unit.IsEnemy) flags |= EUnitFlags.RightSide;
            if (tracked.isAttacking) flags |= EUnitFlags.Attacking;
            if (tracked.isHit) flags |= EUnitFlags.Hit;
            if (unit.IsWalker) flags |= EUnitFlags.Ground;
            if (unit.IsGiant) flags |= EUnitFlags.Giant;
            return flags;
        }

        #endregion
    }
}
