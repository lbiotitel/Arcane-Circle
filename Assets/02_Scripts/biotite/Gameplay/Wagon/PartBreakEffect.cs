using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace WagonSystem
{
    // 부서진 기물 연출: 주저앉으며 연기를 피우고, 고치면 원래 모양으로 되돌린다
    public class PartBreakEffect
    {
        private const float CRUSH_WIDTH = 1.08f;     // 주저앉으며 옆으로 퍼지는 비율
        private const float CRUSH_HEIGHT = 0.5f;     // 주저앉은 높이 비율
        private const float CRUSH_DURATION = 0.3f;   // 주저앉는 시간 (초)

        private readonly GameObject smokePrefab;
        private readonly List<(Transform root, GameObject smoke)> broken = new List<(Transform root, GameObject smoke)>();

        /// <summary>연기 프리팹을 받는다.</summary>
        /// <param name="smokePrefab">부서진 자리에 피울 연기, 비우면 없음</param>
        public PartBreakEffect(GameObject smokePrefab)
        {
            this.smokePrefab = smokePrefab;
        }

        /// <summary>기물을 주저앉히고 그 자리에 연기를 피운다.</summary>
        /// <param name="root">기물 루트 (피벗이 바닥)</param>
        public void Play(Transform root)
        {
            root.DOKill();
            root.DOScale(new Vector3(CRUSH_WIDTH, CRUSH_HEIGHT, CRUSH_WIDTH), CRUSH_DURATION).SetEase(Ease.OutBounce).SetLink(root.gameObject);
            GameObject smoke = smokePrefab != null ? Object.Instantiate(smokePrefab, root.position, Quaternion.identity, root.parent) : null;
            broken.Add((root, smoke));
        }

        /// <summary>부서진 기물을 모두 원래 모양으로 되돌리고 연기를 치운다.</summary>
        public void Clear()
        {
            for (int i = broken.Count - 1; i >= 0; i--) RestoreAt(i);
        }

        /// <summary>부서진 기물 하나를 원래 모양으로 되돌린다.</summary>
        /// <param name="root">기물 루트</param>
        public void Restore(Transform root)
        {
            int index = broken.FindIndex(item => item.root == root);
            if (index >= 0) RestoreAt(index);
        }

        /// <summary>그 번호의 기물을 되돌리고 목록에서 뺀다.</summary>
        /// <param name="index">부서진 목록 번호</param>
        private void RestoreAt(int index)
        {
            (Transform root, GameObject smoke) = broken[index];
            broken.RemoveAt(index);
            if (smoke != null) Object.Destroy(smoke);
            if (root == null) return;
            root.DOKill();
            root.localScale = Vector3.one;
        }
    }
}
