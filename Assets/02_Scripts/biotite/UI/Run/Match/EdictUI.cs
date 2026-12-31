using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using RunSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UISystem
{
    // 칙령 고르기 화면: 후보마다 두루마리를 펼치고 누른 것을 알리며, 고른 것에 왕의 인장을 찍는다 (시제품, 마우스만)
    public class EdictUI : MonoBehaviour
    {
        private const float OPEN_INTERVAL = 0.12f;   // 두루마리가 차례로 펼쳐지는 간격 (초)
        private const float SEAL_SECONDS = 0.8f;     // 인장을 찍고 화면을 닫기까지 (초)
        private const float HURRY_SECONDS = 5f;      // 남은 시간을 빨갛게 보일 때 (초)

        private static readonly Color CalmColor = new Color(1f, 0.82f, 0.25f);    // 금색
        private static readonly Color HurryColor = new Color(0.88f, 0.28f, 0.29f);   // 인장과 같은 빨강

        [SerializeField] private EdictCard[] cards;   // 후보 두루마리

        [SerializeField] private Image timeFill;      // 줄어드는 시간 막대
        [SerializeField] private TMP_Text timeText;
        private float fullSeconds;                    // 처음 받은 남은 시간, 막대가 가득 찬 값

        public event Action<int> OnPicked;   // 누른 후보 번호

        /// <summary>두루마리를 잇는다.</summary>
        private void Awake()
        {
            for (int i = 0; i < cards.Length; i++)
            {
                int index = i;
                cards[i].OnClicked += () => OnPicked?.Invoke(index);
            }
        }

        /// <summary>화면을 띄우고 후보를 차례로 펼친다.</summary>
        /// <param name="choices">후보 칙령</param>
        public void Show(IReadOnlyList<EdictData> choices)
        {
            gameObject.SetActive(true);
            fullSeconds = 0f;
            for (int i = 0; i < cards.Length; i++)
            {
                bool isUsed = i < choices.Count;
                cards[i].gameObject.SetActive(isUsed);
                if (isUsed) cards[i].Open(choices[i].DisplayName, choices[i].Description, i * OPEN_INTERVAL);
            }
        }

        /// <summary>고른 두루마리에 인장을 찍고 나머지를 흐리게 한 뒤, 볼 시간만큼 기다린다.</summary>
        /// <param name="index">고른 후보 번호</param>
        /// <param name="token">기다림을 멈출 토큰</param>
        /// <returns>작업</returns>
        public async UniTask SealAsync(int index, CancellationToken token)
        {
            for (int i = 0; i < cards.Length; i++)
            {
                if (i == index) cards[i].Stamp(() => Managers.Audio.PlaySfx(Defines.Resource.Audio.SFX_STAMP));
                else cards[i].Fade();
            }
            await UniTask.Delay(TimeSpan.FromSeconds(SEAL_SECONDS), DelayType.UnscaledDeltaTime, cancellationToken: token);
        }

        /// <summary>화면을 닫는다.</summary>
        public void Hide()
        {
            gameObject.SetActive(false);
        }

        /// <summary>남은 시간을 막대와 초로 보인다.</summary>
        /// <param name="seconds">남은 시간 (초)</param>
        public void ShowTime(float seconds)
        {
            fullSeconds = Mathf.Max(fullSeconds, seconds);
            timeFill.rectTransform.anchorMax = new Vector2(seconds / fullSeconds, 1f);
            timeFill.color = timeText.color = seconds <= HURRY_SECONDS ? HurryColor : CalmColor;
            timeText.text = Mathf.CeilToInt(seconds).ToString();
        }
    }
}
