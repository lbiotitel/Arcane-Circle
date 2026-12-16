using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace UISystem
{
    // UI 이미지에서 픽셀 그림 여러 장을 차례로 돌려 보여 준다 (그림 기준점인 발을 자리에 맞춘다)
    public class UISpriteAnimator : MonoBehaviour
    {
        [SerializeField] private Image image;
        [SerializeField, Min(0.01f)] private float frameTime = 0.125f;   // 그림 한 장을 보여 주는 시간 (초)
        [SerializeField, Min(0.1f)] private float pixelScale = 5f;       // 그림 한 픽셀의 화면 크기
        private IReadOnlyList<Sprite> frames;
        private float elapsed;

        /// <summary>그림 묶음을 처음부터 돌린다.</summary>
        /// <param name="sprites">차례로 보여 줄 그림, 비었으면 숨긴다</param>
        public void Play(IReadOnlyList<Sprite> sprites)
        {
            frames = sprites;
            elapsed = 0f;
            image.enabled = frames.Count > 0;
            if (image.enabled) Draw(frames[0]);
        }

        /// <summary>그림에 곱할 색을 바꾼다.</summary>
        /// <param name="color">곱할 색</param>
        public void SetColor(Color color)
        {
            image.color = color;
        }

        /// <summary>시간이 지난 만큼 그림을 넘긴다.</summary>
        private void Update()
        {
            if (frames == null || frames.Count == 0) return;
            elapsed += Time.unscaledDeltaTime;
            Sprite frame = frames[(int)(elapsed / frameTime) % frames.Count];
            if (image.sprite != frame) Draw(frame);
        }

        /// <summary>그림 한 장을 픽셀 크기에 맞춰 그리고 기준점을 자리에 놓는다.</summary>
        /// <param name="frame">보여 줄 그림</param>
        private void Draw(Sprite frame)
        {
            image.sprite = frame;
            image.rectTransform.pivot = frame.pivot / frame.rect.size;
            image.rectTransform.sizeDelta = frame.rect.size * pixelScale;
        }
    }
}
