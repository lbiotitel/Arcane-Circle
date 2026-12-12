using UnityEngine;

namespace UISystem
{
    // 전투 중에는 화면을 나눠 왼쪽에 전투 카메라·HUD, 오른쪽에 가방 창을 두고 마을 전용 HUD(지갑 재화)를 숨기며, 전투가 끝나면 되돌린다
    public class BattleScreenLayout : MonoBehaviour
    {
        [SerializeField] private RectTransform screenArea;                   // 전투 화면 위에 그리는 HUD 묶음, 전투 중에는 왼쪽 영역만 차지
        [SerializeField, Range(0.5f, 1f)] private float battleWidth = 0.75f;  // 전투 중 왼쪽 영역 너비 (화면 비율)
        [SerializeField] private GameObject[] townOnly;                      // 전투 중에 숨길 마을 전용 HUD (배틀씬이 따로 보여 줌)

        /// <summary>전투 여부에 맞게 카메라와 HUD 영역을 나누거나 되돌리고 마을 전용 HUD를 숨기거나 켠다.</summary>
        /// <param name="battle">전투 중인지</param>
        /// <param name="view">플레이어 카메라</param>
        public void SetBattle(bool battle, Camera view)
        {
            float width = battle ? battleWidth : 1f;
            screenArea.anchorMin = Vector2.zero;
            screenArea.anchorMax = new Vector2(width, 1f);
            screenArea.offsetMin = screenArea.offsetMax = Vector2.zero;
            view.rect = new Rect(0f, 0f, width, 1f);
            foreach (GameObject hud in townOnly) hud.SetActive(!battle);
        }
    }
}
