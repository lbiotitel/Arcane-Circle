using UnityEngine;

namespace WagonSystem
{
    // 기물 하나를 씬에 만든다: 모형을 세우고 몸을 붙인 뒤 상태 아이콘과 파티클을 단다
    public class PartFactory
    {
        private const float PIECE_GAP_SCALE = 0.9f;   // 기물 사이에 틈이 보이게 줄이는 모형 배율

        private readonly WagonController owner;

        /// <summary>기물을 실을 마차를 받는다.</summary>
        /// <param name="owner">기물을 실을 마차</param>
        public PartFactory(WagonController owner)
        {
            this.owner = owner;
        }

        /// <summary>기물 모형과 몸을 만든다.</summary>
        /// <param name="part">놓인 기물 (판자 제외)</param>
        /// <param name="parent">부모</param>
        /// <param name="position">차지 칸 가운데의 로컬 위치 (바닥 높이)</param>
        /// <returns>만든 기물의 몸</returns>
        public PartBody Create(PlacedPart part, Transform parent, Vector3 position)
        {
            Transform root = new GameObject(part.Data.name).transform;
            root.SetParent(parent, false);
            root.localPosition = position;
            PartBody body = root.gameObject.AddComponent<PartBody>();
            root.gameObject.layer = owner.gameObject.layer;
            body.Init(part, SpawnModel(part, root), owner.Layout.EffectBank, owner.DuelEventQueue, owner.Wagon.Side);
            body.SetAction(part.Data.CreateAction(body, owner));
            PartStatusIcons.Create(body);
            PartStatusVfx.Create(body);
            return body;
        }

        /// <summary>기물 모형을 기물 회전에 맞춰 세운다.</summary>
        /// <param name="part">놓인 기물</param>
        /// <param name="root">기물 루트</param>
        /// <returns>만든 모형</returns>
        private static Transform SpawnModel(PlacedPart part, Transform root)
        {
            Transform model = Object.Instantiate(part.Data.Model, root).transform;
            model.localPosition = Vector3.zero;
            model.localRotation = Quaternion.Euler(0f, 90f * part.Rotation, 0f);
            model.localScale *= PIECE_GAP_SCALE;
            return model;
        }
    }
}
