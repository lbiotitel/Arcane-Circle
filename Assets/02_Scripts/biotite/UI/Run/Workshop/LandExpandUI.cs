using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CastleSystem;

namespace UISystem
{
    // 토지 확장권이 있으면 땅의 네 변에 버튼을 띄우고, 누른 쪽으로 땅을 한 줄 넓힌다
    public class LandExpandUI : MonoBehaviour
    {
        private const float BUTTON_GAP = 1f;   // 땅 끝 칸에서 버튼까지 거리 (칸)

        // 버튼과 같은 순서의 넓힐 쪽, 격자는 y가 작을수록 화면 위다
        private static readonly Vector2Int[] sides = { Vector2Int.down, Vector2Int.up, Vector2Int.left, Vector2Int.right };

        [SerializeField] private CastleBoardView board;   // 칸을 화면 자리로 바꿔 줄 조립판
        [SerializeField] private Button[] buttons;        // 위·아래·왼쪽·오른쪽 순서
        [SerializeField] private TMP_Text ticketLabel;    // 남은 확장권 수

        private CastleLayout layout;

        /// <summary>버튼마다 넓힐 쪽을 잇는다.</summary>
        private void Awake()
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                Vector2Int side = sides[i];
                buttons[i].onClick.AddListener(() => HandleClick(side));
            }
        }

        /// <summary>버튼 연결을 푼다.</summary>
        private void OnDestroy()
        {
            foreach (Button button in buttons) button.onClick.RemoveAllListeners();
        }

        /// <summary>넓힐 성 조립 모델을 받는다.</summary>
        /// <param name="target">성 조립 모델</param>
        public void Bind(CastleLayout target)
        {
            layout = target;
        }

        /// <summary>확장권이 있을 때만 보이고, 성벽에 닿은 쪽의 버튼은 숨긴다.</summary>
        public void Refresh()
        {
            gameObject.SetActive(layout.LandTickets > 0);
            for (int i = 0; i < buttons.Length; i++) buttons[i].gameObject.SetActive(layout.Board.CanExpand(sides[i]));
            ticketLabel.SetText("토지 확장권 {0}장", layout.LandTickets);
        }

        /// <summary>버튼을 땅의 네 변 바깥에 맞춘다.</summary>
        private void LateUpdate()
        {
            Vector2 half = (Vector2)layout.Board.Land.size * 0.5f + Vector2.one * (BUTTON_GAP - 0.5f);
            for (int i = 0; i < buttons.Length; i++) buttons[i].transform.position = board.ToScreen(layout.Board.LandCenter + sides[i] * half);
        }

        /// <summary>클릭 소리를 내고 그쪽으로 땅을 넓힌다.</summary>
        /// <param name="side">넓힐 쪽</param>
        private void HandleClick(Vector2Int side)
        {
            Managers.Audio.PlayUi(Defines.Resource.Audio.SFX_CLICK);
            layout.TryExpand(side);
        }
    }
}
