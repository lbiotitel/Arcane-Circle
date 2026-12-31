using System.Collections.Generic;
using System.Linq;
using CastleSystem;
using Combat;
using RunSystem;
using Skills;
using UnityEngine;

namespace OnlineSystem
{
    // 보는 쪽에서만 켜진다: 남이 계산한 대결을 받은 장면대로 그리고 (보내는 쪽은 DuelSender), 끊겨 보이지 않게 조금 늦게 장면 사이를 이어 움직인다
    public class DuelReplica : MonoBehaviour
    {
        // 성벽처럼 움직이지 않는 자리를 노리는 대상
        private class FixedTarget : ITargetable
        {
            public Transform TargetPoint { get; }
            public Vector3 Position => TargetPoint.position;
            public bool IsTargetable => TargetPoint != null;
            public bool IsAirborne => false;
            public bool IsLow => true;

            /// <summary>표시할 자리를 받는다.</summary>
            /// <param name="point">자리</param>
            public FixedTarget(Transform point)
            {
                TargetPoint = point;
            }
        }

        private const float AIM_LIFETIME = 5f;    // 성벽을 노린 자리를 치울 때까지 시간 (초), 어떤 탄보다 길다
        public const float DELAY = 0.25f;     // 받은 장면을 늦춰 보이는 시간 (초)
        private const float MAX_LAG = 1f;     // 이보다 밀리면 건너뛰어 따라잡는다 (초)

        [SerializeField] private DuelController duel;   // 성과 성벽을 빌려 쓸 대결, 싸움은 돌리지 않는다
        [SerializeField] private Unit unitPrefab;       // 싸울 때와 같은 병사 프리팹

        private readonly Queue<DuelFrame> frames = new Queue<DuelFrame>();   // 아직 보이지 않은 장면
        private readonly Dictionary<ushort, UnitPuppet> puppets = new Dictionary<ushort, UnitPuppet>();
        private readonly Dictionary<PieceStatusState, PartStatusVfx> pieceVfx = new Dictionary<PieceStatusState, PartStatusVfx>();   // 지금 켜 둔 기물 파티클
        private Dictionary<string, UnitData> looks;   // 이름으로 찾는 병사 데이터
        private Dictionary<string, GameObject> blastPrefabs;   // 이름으로 찾는 폭발 프리팹, 처음 터질 때 모은다
        private Dictionary<string, SkillData> skills;          // 이름으로 찾는 스킬
        private int shotIndex;    // 다음 장면에서 보일 차례인 발사
        private int blastIndex;   // 다음 장면에서 보일 차례인 폭발
        private int skillIndex;   // 다음 장면에서 보일 차례인 스킬

        private DuelFrame shown;    // 지금 보이는 장면, 아직이면 null
        private float playTime;     // 보이는 시각 (보낸 컴퓨터 기준, 초)
        private float newestTime;   // 받은 가장 새 장면의 시각
        private bool isFlipped;     // 좌우를 뒤집어 보일지

        #region 열고 닫기

        /// <summary>장면을 받아 보이기 시작한다.</summary>
        /// <param name="isFlipped">계산하는 사람의 상대라 좌우를 뒤집을지</param>
        public void Begin(bool isFlipped)
        {
            End();
            this.isFlipped = isFlipped;
            looks ??= Resources.FindObjectsOfTypeAll<UnitData>().GroupBy(data => data.name).ToDictionary(group => group.Key, group => group.First());   // 기물 데이터가 이미 모두 불러 두었다
            skills ??= Resources.FindObjectsOfTypeAll<SkillData>().GroupBy(data => data.name).ToDictionary(group => group.Key, group => group.First());
            enabled = true;
            duel.BeginMirror();
        }

        /// <summary>병사 그림과 기물 파티클을 치우고 대결을 멈춘다.</summary>
        public void End()
        {
            if (!enabled) return;
            enabled = false;
            frames.Clear();
            shotIndex = 0;
            blastIndex = 0;
            skillIndex = 0;
            shown = null;
            foreach (UnitPuppet puppet in puppets.Values) puppet.Remove();
            puppets.Clear();
            ShowPieceStatuses(new List<PieceStatusState>());
            duel.StopFighting();
        }

        /// <summary>받은 장면을 차례에 넣는다.</summary>
        /// <param name="frame">받은 장면</param>
        public void Receive(DuelFrame frame)
        {
            if (!enabled) return;
            if (isFlipped) frame.Flip();
            bool isEmpty = frames.Count == 0;   // 처음이거나 늦게 와서 바닥났으면 다시 조금 모은다
            if (isEmpty || frame.Time - playTime > MAX_LAG) playTime = frame.Time - DELAY;
            newestTime = frame.Time;
            frames.Enqueue(frame);
        }

        #endregion

        #region 그리기

        /// <summary>시각이 된 장면을 보이고, 다음 장면 쪽으로 병사를 이어 움직인다.</summary>
        private void Update()
        {
            playTime = Mathf.Min(playTime + Time.unscaledDeltaTime, newestTime);
            foreach (UnitPuppet puppet in puppets.Values) puppet.Tick(Time.deltaTime);
            while (frames.Count > 0)
            {
                PlayEvents(frames.Peek());
                if (frames.Peek().Time > playTime) break;
                Show(frames.Dequeue());
                shotIndex = 0;
                blastIndex = 0;
                skillIndex = 0;
            }
            if (shown == null || frames.Count == 0) return;
            DuelFrame next = frames.Peek();
            float step = Mathf.InverseLerp(shown.Time, next.Time, playTime);
            foreach (UnitState unit in next.Units)
            {
                if (puppets.TryGetValue(unit.Id, out UnitPuppet puppet)) puppet.MoveToward(duel.Center + unit.Position, step);
            }
        }

        /// <summary>장면 하나를 보인다: 성벽을 맞추고, 새 병사를 세우고, 없어진 병사를 쓰러뜨린다.</summary>
        /// <param name="frame">장면</param>
        private void Show(DuelFrame frame)
        {
            shown = frame;
            duel.Mirror(frame.IsFighting, frame.Clock, FindFront(frame));
            duel.PlayerCastle.ShowWall(frame.LeftHp, frame.LeftMaxHp);
            duel.EnemyCastle.ShowWall(frame.RightHp, frame.RightMaxHp);
            ShowPieceStatuses(frame.PieceStatuses);
            HashSet<ushort> gone = new HashSet<ushort>(puppets.Keys);
            bool isAnyHit = false;
            foreach (UnitState unit in frame.Units)
            {
                Vector3 position = duel.Center + unit.Position;
                if (!puppets.TryGetValue(unit.Id, out UnitPuppet puppet)) puppet = CreatePuppet(unit, frame.Looks[unit.Look], position);
                puppet.Apply(unit, position);
                gone.Remove(unit.Id);
                isAnyHit |= unit.Flags.HasFlag(EUnitFlags.Hit);
            }
            foreach (ushort id in gone)
            {
                puppets[id].Fall();
                puppets.Remove(id);
            }
            if (isAnyHit) Managers.Audio.PlaySfx(Defines.Resource.Audio.SFX_HIT);
        }

        /// <summary>장면 속 병사로 두 편이 맞붙은 자리를 찾는다.</summary>
        /// <param name="frame">장면</param>
        /// <returns>맞붙은 자리 (월드 x)</returns>
        private float FindFront(DuelFrame frame)
        {
            float middle = duel.Center.x;
            ILookup<bool, float> sides = frame.Units.ToLookup(unit => unit.Flags.HasFlag(EUnitFlags.RightSide), unit => middle + unit.Position.x);
            return DuelController.GetFront(DuelController.GetFrontLine(sides[false], false), DuelController.GetFrontLine(sides[true], true), middle);
        }

        /// <summary>새로 걸린 기물 상태이상의 파티클을 켜고 풀린 것을 끈다.</summary>
        /// <param name="states">지금 걸려 있는 것 모두</param>
        private void ShowPieceStatuses(List<PieceStatusState> states)
        {
            foreach (PieceStatusState ended in pieceVfx.Keys.Except(states).ToList())
            {
                PartStatusVfx vfx = pieceVfx[ended];
                if (vfx != null) vfx.Stop(StatusFactory.Get(ended.Status));   // 성을 새로 지었으면 이미 없다
                pieceVfx.Remove(ended);
            }
            foreach (PieceStatusState state in states)
            {
                if (pieceVfx.ContainsKey(state)) continue;
                PartBody body = PieceCell.Find(GetCastle(state.IsRightSide), state.Cell);
                if (body == null) continue;
                PartStatusVfx vfx = body.GetComponent<PartStatusVfx>();
                vfx.Play(StatusFactory.Get(state.Status));
                pieceVfx.Add(state, vfx);
            }
        }

        /// <summary>그쪽 성을 고른다.</summary>
        /// <param name="isRightSide">오른쪽 성인지</param>
        /// <returns>성</returns>
        private CastleController GetCastle(bool isRightSide)
        {
            return isRightSide ? duel.EnemyCastleController : duel.PlayerCastleController;
        }

        /// <summary>싸울 때와 같은 병사를 그림만 켜서 세운다.</summary>
        /// <param name="state">병사 상태</param>
        /// <param name="look">병사 데이터 이름</param>
        /// <param name="position">자리 (월드)</param>
        /// <returns>그림만 켜진 병사</returns>
        private UnitPuppet CreatePuppet(UnitState state, string look, Vector3 position)
        {
            looks.TryGetValue(look, out UnitData data);
            Unit unit = Instantiate(unitPrefab, position, Quaternion.identity);
            UnitPuppet puppet = new UnitPuppet(unit, data, state.Size);
            puppets.Add(state.Id, puppet);
            return puppet;
        }

        #endregion

        #region 발사와 폭발과 스킬

        /// <summary>시각이 된 발사와 폭발과 스킬을 차례로 보인다.</summary>
        /// <param name="frame">다음에 보일 장면</param>
        private void PlayEvents(DuelFrame frame)
        {
            for (; shotIndex < frame.Shots.Count && frame.Time - frame.Shots[shotIndex].Lead <= playTime; shotIndex++) PlayShot(frame.Shots[shotIndex]);
            for (; blastIndex < frame.Blasts.Count && frame.Time - frame.Blasts[blastIndex].Lead <= playTime; blastIndex++) PlayBlast(frame.Blasts[blastIndex]);
            for (; skillIndex < frame.Skills.Count && frame.Time - frame.Skills[skillIndex].Lead <= playTime; skillIndex++) PlaySkill(frame.Skills[skillIndex], frame.Looks);
        }

        /// <summary>쏜 포탑이나 병사가 피해 없는 탄을 쏘게 한다, 쏜 쪽이나 노린 병사가 없으면 넘어간다.</summary>
        /// <param name="shot">발사</param>
        private void PlayShot(ShotState shot)
        {
            ITargetable target = FindTarget(shot);
            if (target == null) return;
            if (shot.IsTurret)
            {
                PartBody body = PieceCell.Find(GetCastle(shot.IsRightSide), shot.Shooter);
                if (body != null && body.PartAction is Turret turret) turret.ShowShot(target);
            }
            else if (puppets.TryGetValue(shot.Shooter, out UnitPuppet shooter)) shooter.ShowShot(target);
        }

        /// <summary>노린 병사를 찾거나, 병사가 아니면 노린 자리를 만든다.</summary>
        /// <param name="shot">발사</param>
        /// <returns>대상, 노린 병사가 이미 없으면 null</returns>
        private ITargetable FindTarget(ShotState shot)
        {
            if (shot.HasTarget) return puppets.TryGetValue(shot.Target, out UnitPuppet puppet) ? puppet : null;
            Transform point = new GameObject("ShotAim").transform;
            point.SetParent(transform, false);
            point.position = duel.Center + shot.Aim;
            Destroy(point.gameObject, AIM_LIFETIME);
            return new FixedTarget(point);
        }

        /// <summary>그 병사가 스킬을 쓰거나 받은 모습을 내게 한다.</summary>
        /// <param name="state">스킬 모습</param>
        /// <param name="names">장면의 이름 목록</param>
        private void PlaySkill(SkillState state, List<string> names)
        {
            if (!puppets.TryGetValue(state.Unit, out UnitPuppet puppet)) return;
            if (skills.TryGetValue(names[state.Look], out SkillData skill)) puppet.ShowSkill(skill, state.IsHit);
        }

        /// <summary>같은 폭발 VFX를 그 자리에 튼다.</summary>
        /// <param name="blast">폭발</param>
        private void PlayBlast(BlastState blast)
        {
            blastPrefabs ??= Resources.FindObjectsOfTypeAll<GameObject>().Where(found => !found.scene.IsValid() && found.transform.parent == null).GroupBy(found => found.name).ToDictionary(group => group.Key, group => group.First());   // 기물 데이터가 이미 모두 불러 두었다
            if (blastPrefabs.TryGetValue(blast.Look, out GameObject prefab)) duel.PlayerCastleController.PlayBlast(prefab, blast.Size, duel.Center + blast.Position);
        }

        #endregion
    }
}
