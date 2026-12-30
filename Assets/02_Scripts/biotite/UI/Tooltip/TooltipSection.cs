using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UISystem
{
    // 툴팁 구역 상자 하나, 제목과 왼쪽 글·오른쪽 값을 종류에 맞는 색으로 그린다
    public class TooltipSection : MonoBehaviour
    {
        private static readonly Color BoxColor = new Color(0.2f, 0.27f, 0.4f);
        private static readonly Color ReceivedBoxColor = new Color(0.1f, 0.42f, 0.32f);

        private static readonly Color ConditionColor = new Color(0.95f, 0.76f, 0.25f);
        private static readonly Color MutedColor = new Color(0.5f, 0.57f, 0.69f);
        private static readonly Color ReceivedColor = new Color(0.25f, 0.88f, 0.56f);
        private static readonly Color BodyColor = new Color(0.9f, 0.93f, 0.97f);
        private static readonly Color StatNameColor = new Color(0.68f, 0.74f, 0.84f);

        private const string ROW_HEIGHT = "<line-height=34>";   // 아이콘이 있어도 이름과 값의 줄 높이를 같게

        [SerializeField] private Image box;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private TMP_Text valueText;   // 왼쪽 글과 줄을 맞춘 오른쪽 값
        [SerializeField] private Image icon;           // 막사 병사 그림, 없으면 끈다

        /// <summary>구역 글을 쓰고 제목이 없으면 제목 줄을 끈다.</summary>
        /// <param name="block">구역 글</param>
        public void Show(TooltipBlock block)
        {
            bool received = block.Kind == ETooltipBlock.Received;
            gameObject.SetActive(true);
            box.color = received ? ReceivedBoxColor : BoxColor;
            titleText.gameObject.SetActive(block.Title.Length > 0);
            titleText.text = block.Title;
            bool isEffect = block.Kind == ETooltipBlock.Effect || block.Kind == ETooltipBlock.Skill || block.Kind == ETooltipBlock.Fusion;
            titleText.color = received ? ReceivedColor : isEffect ? ConditionColor : MutedColor;
            bodyText.text = ROW_HEIGHT + block.Body;
            bodyText.color = received ? ReceivedColor : isEffect ? BodyColor : StatNameColor;
            valueText.text = ROW_HEIGHT + block.Values;
            if (icon == null) return;
            icon.gameObject.SetActive(block.Icon != null);
            icon.sprite = block.Icon;
        }
    }
}
