using UnityEngine;
using UnityEngine.UI;

namespace Rank.UI
{
    // 타이틀의 리더보드 패널에 붙어, 누르면 리더보드 창을 연다
    [RequireComponent(typeof(Button))]
    public class LeaderboardButton : MonoBehaviour
    {
        private Button button;

        /// <summary>버튼을 연결한다.</summary>
        private void Awake()
        {
            button = GetComponent<Button>();
            button.onClick.AddListener(HandleClicked);
        }

        /// <summary>버튼 연결을 푼다.</summary>
        private void OnDestroy()
        {
            button.onClick.RemoveListener(HandleClicked);
        }

        /// <summary>클릭 소리를 내고 리더보드 창을 연다 (게임 씬으로 넘어가는 중이면 무시한다).</summary>
        private void HandleClicked()
        {
            if (Managers.Scene.IsTransitioning)
            {
                return;
            }
            Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
            Managers.UI.Popup.Open<LeaderboardUI>();
        }
    }
}
