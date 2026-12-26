using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UISystem
{
    // 대결 중 시간초 아래에 보이는 멈춤·재생·빠르게 버튼, 고른 재생 속도는 다음 대결에도 이어진다 (멈춤은 이어지지 않는다)
    public class DuelSpeedUI : MonoBehaviour
    {
        private const float PAUSED = 0f;
        private const float NORMAL_SPEED = 1f;
        private const float FAST_SPEED = 1.5f;
        private static readonly Color ActiveColor = new Color(1f, 0.84f, 0.3f, 1f);
        private static readonly Color IdleColor = new Color(0.7f, 0.75f, 0.9f, 1f);

        [SerializeField] private Button pauseButton;
        [SerializeField] private Button playButton;
        [SerializeField] private Button fastButton;
        [SerializeField] private TMP_Text pauseLabel;
        [SerializeField] private TMP_Text playLabel;
        [SerializeField] private TMP_Text fastLabel;

        private float playSpeed = NORMAL_SPEED;   // 멈춤을 풀면 돌아갈 속도
        private float speed = NORMAL_SPEED;

        /// <summary>버튼을 연결한다.</summary>
        private void Awake()
        {
            pauseButton.onClick.AddListener(HandlePause);
            playButton.onClick.AddListener(HandlePlay);
            fastButton.onClick.AddListener(HandleFast);
        }

        /// <summary>버튼 연결을 푼다.</summary>
        private void OnDestroy()
        {
            pauseButton.onClick.RemoveListener(HandlePause);
            playButton.onClick.RemoveListener(HandlePlay);
            fastButton.onClick.RemoveListener(HandleFast);
        }

        /// <summary>보이고 지난번 재생 속도를 건다.</summary>
        public void Show()
        {
            gameObject.SetActive(true);
            SetSpeed(playSpeed);
        }

        /// <summary>숨기고 시간을 원래대로 돌린다.</summary>
        public void Hide()
        {
            gameObject.SetActive(false);
            Time.timeScale = NORMAL_SPEED;
        }

        /// <summary>클릭 소리를 내고 멈춘다.</summary>
        private void HandlePause()
        {
            Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
            SetSpeed(PAUSED);
        }

        /// <summary>클릭 소리를 내고 보통 속도로 재생한다.</summary>
        private void HandlePlay()
        {
            Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
            SetSpeed(NORMAL_SPEED);
        }

        /// <summary>클릭 소리를 내고 빠르게 재생한다.</summary>
        private void HandleFast()
        {
            Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
            SetSpeed(FAST_SPEED);
        }

        /// <summary>시간 배율을 걸고 고른 버튼만 밝힌다.</summary>
        /// <param name="value">시간 배율</param>
        private void SetSpeed(float value)
        {
            speed = value;
            if (value > 0f) playSpeed = value;
            Time.timeScale = value;
            pauseLabel.color = speed == PAUSED ? ActiveColor : IdleColor;
            playLabel.color = speed == NORMAL_SPEED ? ActiveColor : IdleColor;
            fastLabel.color = speed == FAST_SPEED ? ActiveColor : IdleColor;
        }
    }
}
