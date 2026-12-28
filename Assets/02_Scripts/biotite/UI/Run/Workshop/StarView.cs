using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace UISystem
{
    // 조립판에서 보고 있는 기물의 별 칸마다 별 그림을 띄운다, 켜진 별과 빈 별은 그림이 다르다
    public class StarView : MonoBehaviour
    {
        [SerializeField] private Sprite litSprite;     // 알맞은 기물이 놓인 별
        [SerializeField] private Sprite emptySprite;   // 아직 빈 별
        [SerializeField, Min(1f)] private float size = 48f;   // 별 한 변 (UI 단위, 그림이 16픽셀이라 16의 배수가 또렷하다)

        private readonly List<Image> images = new List<Image>();
        private readonly List<Vector2Int> cells = new List<Vector2Int>();   // 지금 별을 띄운 칸

        /// <summary>별 칸마다 별을 띄운다.</summary>
        /// <param name="stars">별 칸</param>
        /// <param name="litStars">그중 켜진 칸</param>
        public void Show(IReadOnlyList<Vector2Int> stars, IReadOnlyList<Vector2Int> litStars)
        {
            Hide();
            cells.AddRange(stars);
            while (images.Count < cells.Count) images.Add(CreateImage());
            for (int i = 0; i < cells.Count; i++)
            {
                images[i].gameObject.SetActive(true);
                images[i].sprite = litStars.Contains(cells[i]) ? litSprite : emptySprite;
            }
        }

        /// <summary>별을 모두 숨긴다.</summary>
        public void Hide()
        {
            cells.Clear();
            foreach (Image image in images) if (image != null) image.gameObject.SetActive(false);   // 씬을 닫을 때는 먼저 파괴됐을 수 있다
        }

        /// <summary>띄운 별을 조립판 칸이 보이는 자리로 옮긴다.</summary>
        /// <param name="board">칸의 화면 좌표를 아는 조립판</param>
        public void Follow(CastleBoardView board)
        {
            for (int i = 0; i < cells.Count; i++) images[i].transform.position = board.ToScreen(cells[i]);
        }

        /// <summary>별 그림 하나를 만든다.</summary>
        /// <returns>만든 그림</returns>
        private Image CreateImage()
        {
            Image image = new GameObject("Star", typeof(RectTransform)).AddComponent<Image>();
            image.raycastTarget = false;
            image.rectTransform.SetParent(transform, false);
            image.rectTransform.sizeDelta = Vector2.one * size;
            return image;
        }
    }
}
