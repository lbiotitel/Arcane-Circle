using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Rank.UI
{
    // 티어 그림 한 칸, 그림은 이 프리팹 한 곳에만 연결한다
    public class TierIcon : MonoBehaviour
    {
        [SerializeField] private Image image;
        [SerializeField] private List<Sprite> sprites = new List<Sprite>();   // ERankTier 순서

        /// <summary>티어의 그림을 보인다.</summary>
        /// <param name="tier">티어</param>
        public void Show(ERankTier tier)
        {
            image.sprite = sprites[(int)tier];
            gameObject.SetActive(true);
        }
    }
}
