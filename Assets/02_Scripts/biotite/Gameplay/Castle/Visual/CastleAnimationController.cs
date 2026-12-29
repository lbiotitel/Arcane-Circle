using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace CastleSystem
{
    // 성 연출: 기물의 설치·솟기·발동·그을음 연출을 튼다
    public class CastleAnimationController
    {
        private const float TRIGGER_PUNCH = 0.25f;      // 능력이 발동할 때 기물이 튀는 비율
        private const float TRIGGER_DURATION = 0.3f;    // 튀는 시간 (초)

        private const float ROYAL_RISE_DEPTH = 5f;       // 왕성이 솟기 시작하는 땅속 깊이, 왕성 높이보다 깊다 (m)
        private const float ROYAL_RISE_DURATION = 1.2f;  // 왕성이 솟는 시간 (초)
        private const float ROYAL_PUNCH = 0.06f;         // 기물을 놓을 때 왕성이 튀는 비율

        private readonly PartBuildEffect buildEffect;
        private readonly CastleScorch castleScorch = new CastleScorch();

        private IReadOnlyList<PartBody> pieces = new List<PartBody>();   // 판자를 뺀 기물
        private readonly Dictionary<PlacedPart, (Vector2Int position, int rotation)> built = new Dictionary<PlacedPart, (Vector2Int position, int rotation)>();   // 직전에 만든 기물 상태, 바뀐 기물을 찾는다

        public bool IsSettled => true;   // hoon의 SimRunner가 읽어 남겨 둔 값, 성은 앉거나 걷지 않아 항상 준비돼 있다

        #region 준비

        /// <summary>만든 모형의 부모를 받고 연출을 준비한다.</summary>
        /// <param name="visual">연출 프리팹 묶음</param>
        public CastleAnimationController(CastleVisualData visual)
        {
            buildEffect = new PartBuildEffect(visual.BuildMaterial);
        }

        /// <summary>새로 만든 모형을 받아 새로 놓이거나 바뀐 기물에 설치 연출을 걸고 번쩍일 렌더러를 모은다.</summary>
        /// <param name="layout">성 조립 모델</param>
        /// <param name="planks">깐 판자와 그 기물</param>
        /// <param name="pieces">판자를 뺀 기물</param>
        /// <param name="isPlayingEffects">설치 연출을 걸지</param>
        /// <returns>설치 연출을 건 것이 있는지</returns>
        public bool Bind(CastleLayout layout, IReadOnlyList<(PlacedPart part, Transform model)> planks, IReadOnlyList<PartBody> pieces, bool isPlayingEffects)
        {
            this.pieces = pieces;
            bool isBuilt = isPlayingEffects && PlayBuild(planks);
            built.Clear();
            foreach (PlacedPart part in layout.Placed) built[part] = (part.Position, part.Rotation);
            castleScorch.Track(pieces);
            return isBuilt;
        }

        #endregion

        #region 발동하고 그을리는 연출

        /// <summary>능력이 발동한 기물을 튀긴다.</summary>
        /// <param name="body">능력을 가진 기물</param>
        public static void PlayTrigger(PartBody body)
        {
            Transform root = body.transform;
            root.DOKill(true);
            root.DOPunchScale(Vector3.one * TRIGGER_PUNCH, TRIGGER_DURATION, 6, 0.6f).SetLink(root.gameObject);
        }

        /// <summary>남은 부대 체력에 맞춰 모든 기물을 그을린다.</summary>
        /// <param name="hpRatio">남은 부대 체력 비율</param>
        public void SetScorch(float hpRatio)
        {
            castleScorch.Set(hpRatio);
        }


        #endregion

        #region 새로 놓는 연출

        /// <summary>새로 놓이거나 옮긴 판자를 떨어뜨리고 기물을 솟아오르게 한다.</summary>
        /// <param name="planks">깐 판자와 그 기물</param>
        /// <returns>새로 놓이거나 옮긴 것이 있는지</returns>
        private bool PlayBuild(IReadOnlyList<(PlacedPart part, Transform model)> planks)
        {
            List<Transform> dropped = new List<Transform>();
            foreach ((PlacedPart part, Transform model) in planks) if (IsMoved(part)) dropped.Add(model);
            buildEffect.PlayDrop(dropped);
            bool isBuilt = dropped.Count > 0;
            foreach (PartBody piece in pieces)
            {
                if (!IsMoved(piece.Part)) continue;
                buildEffect.PlayPlace(piece.transform, piece.Part.Data.Color);
                isBuilt = true;
            }
            return isBuilt;
        }

        /// <summary>모든 기물을 땅에서 솟아오르게 한다.</summary>
        public void PlayRise()
        {
            foreach (PartBody piece in pieces) buildEffect.PlayPlace(piece.transform, piece.Part.Data.Color);
        }

        /// <summary>왕성을 땅속에서 제자리로 솟아오르게 한다.</summary>
        /// <param name="royalCastle">제자리에 세운 왕성</param>
        public void PlayRoyalRise(Transform royalCastle)
        {
            royalCastle.DOLocalMoveY(-ROYAL_RISE_DEPTH, ROYAL_RISE_DURATION).From(true).SetEase(Ease.OutCubic).SetLink(royalCastle.gameObject);
        }

        /// <summary>기물로 강해진 느낌이 나게 왕성을 튀긴다.</summary>
        /// <param name="royalCastle">세워 둔 왕성</param>
        public void PlayRoyalPunch(Transform royalCastle)
        {
            royalCastle.DOKill(true);
            royalCastle.DOPunchScale(Vector3.one * ROYAL_PUNCH, TRIGGER_DURATION, 6, 0.6f).SetLink(royalCastle.gameObject);
        }

        /// <summary>직전에 없던 기물이거나 자리·회전이 바뀌었는지 확인한다.</summary>
        /// <param name="part">놓인 기물</param>
        /// <returns>새로 놓이거나 옮겨졌는지</returns>
        private bool IsMoved(PlacedPart part)
        {
            return !built.TryGetValue(part, out var before) || before.position != part.Position || before.rotation != part.Rotation;
        }

        #endregion
    }
}
