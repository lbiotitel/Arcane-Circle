using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UISystem
{
    // 지금 지역의 출발부터 영주 도시까지를 슬라이더로 보이고, 상단을 만나는 지점에 눈금을 찍고 간 거리를 쓴다 (RunnerController가 직접 부른다)
    public class RunTimelineUI : MonoBehaviour
    {
        [SerializeField] private Slider slider;            // 손잡이가 지금 마차 위치
        [SerializeField] private RectTransform tickArea;   // 눈금을 놓을 줄 (가로 0~1 = 출발~영주)
        [SerializeField] private RectTransform tickTemplate;   // 꺼 둔 눈금 원본
        [SerializeField] private TMP_Text distanceText;    // "120 / 500 m"
        private readonly List<RectTransform> ticks = new List<RectTransform>();

        private float shownStart = -1f;    // 마지막으로 눈금을 만든 지역 시작 (m)
        private float shownLength = -1f;
        private float shownGap = -1f;
        private int shownMeters = -1;      // 마지막으로 쓴 간 거리 (m)

        /// <summary>지역이나 눈금 간격이 바뀌면 눈금을 다시 찍고, 손잡이와 간 거리를 맞춘다.</summary>
        /// <param name="start">지금 지역이 시작된 거리 (m)</param>
        /// <param name="length">지역 길이 (m), 끝에서 영주</param>
        /// <param name="gap">상단을 만나는 간격 (m)</param>
        /// <param name="distance">지금까지 간 거리 (m)</param>
        public void SetProgress(float start, float length, float gap, float distance)
        {
            if (start != shownStart || length != shownLength || gap != shownGap) BuildTicks(start, length, gap);
            float along = Mathf.Clamp(distance - start, 0f, length);
            slider.value = along / length;
            int meters = Mathf.FloorToInt(along);
            if (meters == shownMeters) return;
            shownMeters = meters;
            distanceText.text = $"{meters} / {length:0} m";
        }

        /// <summary>지역 안에서 상단을 만나는 거리마다 눈금을 찍는다.</summary>
        /// <param name="start">지역 시작 거리 (m)</param>
        /// <param name="length">지역 길이 (m)</param>
        /// <param name="gap">상단을 만나는 간격 (m)</param>
        private void BuildTicks(float start, float length, float gap)
        {
            shownStart = start;
            shownLength = length;
            shownGap = gap;
            foreach (RectTransform tick in ticks) Destroy(tick.gameObject);
            ticks.Clear();
            for (float along = gap; along < length - 0.01f; along += gap)
            {
                RectTransform tick = Instantiate(tickTemplate, tickArea);
                float x = along / length;
                tick.anchorMin = new Vector2(x, tick.anchorMin.y);
                tick.anchorMax = new Vector2(x, tick.anchorMax.y);
                tick.anchoredPosition = new Vector2(0f, tick.anchoredPosition.y);
                tick.gameObject.SetActive(true);
                ticks.Add(tick);
            }
        }
    }
}
