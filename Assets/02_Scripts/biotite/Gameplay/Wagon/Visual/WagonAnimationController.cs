using System.Collections.Generic;
using Combat;
using DG.Tweening;
using UnityEngine;

namespace WagonSystem
{
    // 마차 연출: 걷는 흔들림·앉기·문으로 차체 자세를 맞추고, 기물의 설치·파손·피격·발동 연출을 튼다
    public class WagonAnimationController
    {
        private const float SWAY_ANGLE = 1.2f;        // 좌우로 기우는 최대 각도 (도)
        private const float SIT_TIME = 0.6f;          // 앉거나 일어서는 시간 (초)
        private const float STEADY_TIME = 0.4f;       // 몸통이 흔들리거나 멈추기까지 시간 (초)

        private const float SCORCHED = 0.45f;         // 거의 부서진 기물의 밝기
        private const float BROKEN = 0.2f;            // 부서진 기물의 밝기

        private const float TRIGGER_PUNCH = 0.25f;      // 능력이 발동할 때 기물이 튀는 비율
        private const float TRIGGER_DURATION = 0.3f;    // 튀는 시간 (초)

        private readonly Transform body;      // 흔들릴 차체
        private readonly Vector3 bodyBase;

        private readonly PartBuildEffect buildEffect;
        private readonly PartBreakEffect breakEffect;
        private readonly WagonHitEffect hitEffect;
        private readonly ParticleSystem hitSpark;   // 맞은 기물의 겉면에서 튀는 불꽃

        private FortressData fortress;   // 종족의 이동 요새
        private FortressFrame frame;     // 지금 세운 요새, 아직 안 세웠으면 null

        private IReadOnlyList<RunnerPart> pieces = new List<RunnerPart>();   // 판자를 뺀 기물
        private readonly Dictionary<PlacedPart, (Vector2Int position, int rotation)> built = new Dictionary<PlacedPart, (Vector2Int position, int rotation)>();   // 직전에 만든 기물 상태, 바뀐 기물을 찾는다

        private float bounce;                         // 가면서 튀어 오른 높이 (m)
        private float tilt;                           // 가면서 기운 각도 (도)
        public float Rolled { get; private set; }     // 지금까지 구른 거리 (m)

        private bool steady;       // 걸어도 몸통을 흔들지 않을지 (배치 중)
        private float sway = 1f;   // 흔들리는 정도 (0~1)

        private bool seated;       // 앉으려는지
        private float seat;        // 앉은 정도 (0~1)
        public bool IsSettled => seated ? seat >= 1f && frame.Gate.IsOpen : seat <= 0f;   // 다 앉아 문을 열었거나 다 일어섰는지

        /// <summary>움직일 차체를 받고 연출을 준비한다.</summary>
        /// <param name="body">흔들릴 차체</param>
        /// <param name="root">불꽃을 둘 마차 루트</param>
        /// <param name="visual">연출 프리팹 묶음</param>
        public WagonAnimationController(Transform body, Transform root, WagonVisualData visual)
        {
            this.body = body;
            bodyBase = body.localPosition;
            buildEffect = new PartBuildEffect(visual.BuildMaterial);
            breakEffect = new PartBreakEffect(visual.SmokePrefab, visual.ExplosionPrefab);
            hitEffect = new WagonHitEffect(body);
            hitSpark = Object.Instantiate(visual.HitSparkPrefab, root);
        }

        /// <summary>걸음 값을 줄 요새를 바꾸고 일어선 자세로 되돌린다.</summary>
        /// <param name="data">종족의 이동 요새</param>
        public void ResetPose(FortressData data)
        {
            fortress = data;
            seated = false;
            seat = 0f;
        }

        /// <summary>새로 만든 모형을 받아 새로 놓이거나 바뀐 기물에 설치 연출을 걸고 번쩍일 렌더러를 모은다.</summary>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="frame">새로 세운 요새</param>
        /// <param name="model">만든 모형의 부모</param>
        /// <param name="pieces">판자를 뺀 기물</param>
        /// <param name="playEffects">설치 연출을 걸지</param>
        public void Bind(WagonLayout layout, FortressFrame frame, Transform model, IReadOnlyList<RunnerPart> pieces, bool playEffects)
        {
            this.frame = frame;
            this.pieces = pieces;
            if (playEffects) PlayBuild();
            built.Clear();
            foreach (PlacedPart part in layout.Placed) built[part] = (part.Position, part.Rotation);
            hitEffect.Track(model, pieces);
        }

        /// <summary>몸을 내려 문을 열거나, 문을 닫고 일어서기 시작한다.</summary>
        /// <param name="on">앉을지</param>
        public void SetSeated(bool on)
        {
            seated = on;
        }

        /// <summary>걸어도 몸통을 흔들지 않을지 정한다.</summary>
        /// <param name="on">흔들지 않을지</param>
        public void SetSteady(bool on)
        {
            steady = on;
        }

        /// <summary>간 만큼 이동 요새를 움직이고, 간 거리에 맞춰 차체를 튀기고 기울인다.</summary>
        /// <param name="step">이번 프레임에 간 거리 (m)</param>
        public void Roll(float step)
        {
            Rolled += step;
            if (frame == null) return;
            frame.Drive.Advance(step);
            float phase = Rolled / (fortress.CycleLength * 0.5f) * Mathf.PI;
            bounce = Mathf.Abs(Mathf.Sin(phase)) * fortress.BodyBounce;
            tilt = Mathf.Sin(phase * 0.5f) * SWAY_ANGLE;
        }

        /// <summary>앉거나 일어서며 문을 여닫고, 차체를 흔들림과 앉은 높이에 맞춘다.</summary>
        /// <param name="deltaTime">프레임 시간 (초)</param>
        public void Tick(float deltaTime)
        {
            if (frame == null) return;
            frame.Gate.SetOpen(seated && seat >= 1f);
            if (seated || frame.Gate.IsClosed) seat = Mathf.MoveTowards(seat, seated ? 1f : 0f, deltaTime / SIT_TIME);
            sway = Mathf.MoveTowards(sway, steady || seated ? 0f : 1f, deltaTime / STEADY_TIME);
            body.localPosition = bodyBase + Vector3.up * ((bounce + frame.Drive.Lift) * sway - frame.SitDepth * Mathf.SmoothStep(0f, 1f, seat));
            body.localRotation = Quaternion.Euler(0f, 0f, tilt * sway);
        }

        /// <summary>깎인 기물을 그을리고, 기물이 맞았으면 그 기물만, 아니면 요새만 맞은 연출을 튼다.</summary>
        /// <param name="struck">맞은 기물, 요새가 맞았으면 null</param>
        /// <param name="result">피해 결과</param>
        public void PlayHit(RunnerPart struck, DamageResult result)
        {
            RefreshScorch();
            if (struck == null)
            {
                hitEffect.PlayBody();
                return;
            }
            hitEffect.PlayPart(struck.transform, !result.IsStatus && !struck.Part.IsBroken);
            if (result.IsStatus) return;
            hitSpark.transform.position = result.Attacker is ISkillUser striker ? struck.GetHitPoint(striker.Position) : struck.TargetPoint.position;
            hitSpark.Play();
        }

        /// <summary>능력이 발동한 기물을 튀긴다 (부서진 기물은 무너진 채 둔다).</summary>
        /// <param name="part">능력을 가진 기물</param>
        public void PlayTrigger(RunnerPart part)
        {
            if (part.Part.IsBroken) return;
            Transform root = part.transform;
            root.DOKill(true);
            root.DOPunchScale(Vector3.one * TRIGGER_PUNCH, TRIGGER_DURATION, 6, 0.6f).SetLink(root.gameObject);
        }

        /// <summary>부서진 기물을 폭발시키고 무너뜨린다.</summary>
        /// <param name="part">부서진 기물</param>
        public void PlayBreak(RunnerPart part)
        {
            breakEffect.Play(part.transform, part.TargetPoint.position);
        }

        /// <summary>되살아난 기물의 모양과 색을 되돌린다.</summary>
        /// <param name="part">되살아난 기물</param>
        public void Restore(RunnerPart part)
        {
            breakEffect.Restore(part.transform);
            RefreshScorch();
            hitEffect.Repaint();
        }

        /// <summary>모든 기물의 무너진 모양과 그을림을 되돌린다.</summary>
        public void RestoreAll()
        {
            ClearBroken();
            RefreshScorch();
            hitEffect.Repaint();
        }

        /// <summary>무너진 모양과 연기를 치운다.</summary>
        public void ClearBroken()
        {
            breakEffect.Clear();
        }

        /// <summary>남은 체력에 맞춰 기물마다 그을린 밝기를 정한다.</summary>
        public void RefreshScorch()
        {
            foreach (RunnerPart part in pieces) hitEffect.SetScorch(part.transform, part.Part.IsBroken ? BROKEN : Mathf.Lerp(SCORCHED, 1f, part.HpRatio));
        }

        /// <summary>새로 놓이거나 옮긴 판자를 떨어뜨리고 기물을 솟아오르게 한다.</summary>
        private void PlayBuild()
        {
            List<Transform> dropped = new List<Transform>();
            foreach ((PlacedPart part, Transform model) in frame.Planks) if (IsMoved(part)) dropped.Add(model);
            buildEffect.PlayDrop(dropped);
            foreach (RunnerPart piece in pieces) if (IsMoved(piece.Part)) buildEffect.PlayPlace(piece.transform, piece.Part.Data.Color);
        }

        /// <summary>직전에 없던 기물이거나 자리·회전이 바뀌었는지 확인한다.</summary>
        /// <param name="part">놓인 기물</param>
        /// <returns>새로 놓이거나 옮겨졌는지</returns>
        private bool IsMoved(PlacedPart part)
        {
            return !built.TryGetValue(part, out var before) || before.position != part.Position || before.rotation != part.Rotation;
        }
    }
}
