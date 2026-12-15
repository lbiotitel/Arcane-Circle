using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace WagonSystem
{
    // 마차 부품 설치 연출: 부품이 바닥에서 솟아오르고, 판자가 떨어져 자리 잡고, 레벨업·마법이면 통통 튀며 조각이 흩어진다
    public class PartBuildEffect
    {
        private const float DURATION = 0.35f;     // 솟아오르기·튀기 시간 (초)
        private const float DROP_HEIGHT = 0.6f;   // 판자가 떨어지기 시작하는 높이 (m)
        private const float SQUASH = 1.15f;       // 솟을 때 가로로 퍼지는 비율

        private const int CHIP_COUNT = 6;
        private const float CHIP_SIZE = 0.08f;     // 조각 크기 (m)
        private const float CHIP_SPREAD = 0.55f;   // 조각이 흩어지는 거리 (m)
        private const float CHIP_JUMP = 0.4f;      // 조각이 튀어 오르는 높이 (m)

        private readonly Material chipMaterial;
        private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        /// <summary>조각에 쓸 재질을 받는다.</summary>
        /// <param name="chipMaterial">조각 재질 (_BaseColor로 색을 입힌다)</param>
        public PartBuildEffect(Material chipMaterial)
        {
            this.chipMaterial = chipMaterial;
        }

        /// <summary>부품을 납작하게 눌렀다가 바닥에서 솟아오르게 하고 조각을 흩뿌린다.</summary>
        /// <param name="root">부품 루트 (피벗이 바닥)</param>
        /// <param name="color">조각 색</param>
        public void PlayPlace(Transform root, Color color)
        {
            Vector3 scale = root.localScale;
            root.localScale = new Vector3(scale.x * SQUASH, 0f, scale.z * SQUASH);
            root.DOScale(scale, DURATION).SetEase(Ease.OutBack).SetUpdate(true).SetLink(root.gameObject);
            BurstChips(root, color);
            Managers.Audio.PlaySfx(Defines.Resource.Audio.SFX_BUILD);
        }

        /// <summary>바닥 타일들을 위에서 떨어뜨려 튀며 자리 잡게 한다.</summary>
        /// <param name="tiles">새로 깔린 바닥 타일</param>
        public void PlayDrop(IReadOnlyList<Transform> tiles)
        {
            if (tiles.Count == 0) return;
            foreach (Transform tile in tiles)
            {
                Vector3 end = tile.localPosition;
                tile.localPosition = end + Vector3.up * DROP_HEIGHT;
                tile.DOLocalMove(end, DURATION).SetEase(Ease.OutBounce).SetUpdate(true).SetLink(tile.gameObject);
            }
            Managers.Audio.PlaySfx(Defines.Resource.Audio.SFX_BUILD);
        }

        /// <summary>부품을 통통 튀게 하고 조각을 흩뿌린다 (레벨업·마법).</summary>
        /// <param name="root">부품 루트</param>
        /// <param name="color">조각 색</param>
        /// <param name="sfx">낼 효과음 주소</param>
        public void PlayPop(Transform root, Color color, string sfx)
        {
            root.DOPunchScale(Vector3.one * 0.25f, DURATION, 6, 0.6f).SetUpdate(true).SetLink(root.gameObject);
            BurstChips(root, color);
            Managers.Audio.PlaySfx(sfx);
        }

        /// <summary>부품 바닥에서 작은 조각들을 사방으로 튀겼다가 작아지며 사라지게 한다.</summary>
        /// <param name="root">부품 루트</param>
        /// <param name="color">조각 색</param>
        private void BurstChips(Transform root, Color color)
        {
            for (int i = 0; i < CHIP_COUNT; i++)
            {
                GameObject chip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(chip.GetComponent<Collider>());
                chip.transform.SetParent(root.parent, false);
                chip.transform.SetPositionAndRotation(root.position, Random.rotation);
                chip.transform.localScale = Vector3.one * CHIP_SIZE;
                Renderer renderer = chip.GetComponent<Renderer>();
                renderer.sharedMaterial = chipMaterial;
                renderer.GetPropertyBlock(block);
                block.SetColor("_BaseColor", color);
                renderer.SetPropertyBlock(block);
                float angle = (i + Random.value * 0.5f) / CHIP_COUNT * Mathf.PI * 2f;
                Vector3 target = root.position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * CHIP_SPREAD * Random.Range(0.6f, 1f);
                chip.transform.DOJump(target, CHIP_JUMP, 1, DURATION * 1.4f).SetUpdate(true).SetLink(chip);
                chip.transform.DOScale(0f, DURATION * 1.4f).SetEase(Ease.InQuad).SetUpdate(true).SetLink(chip).OnComplete(() => Object.Destroy(chip));
            }
        }
    }
}
