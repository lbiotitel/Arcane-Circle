using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Stats.UI
{
    // 패시브 트리 시트 오른쪽 위의 스탯 패널, 클래스 칸과 그룹 제목·스탯 줄을 받은 값대로 그린다
    public class StatPanel : MonoBehaviour
    {
        [SerializeField] private Image classIcon;
        [SerializeField] private TMP_Text classNameText;

        [SerializeField] private RectTransform listContent;   // 그룹 제목과 줄이 쌓일 부모 (세로 레이아웃)
        [SerializeField] private TMP_Text groupTitlePrefab;
        [SerializeField] private StatRowView rowPrefab;

        private readonly Dictionary<EStatType, StatRowView> rows = new Dictionary<EStatType, StatRowView>();

        /// <summary>클래스 이름과 아이콘을 그린다.</summary>
        /// <param name="className">클래스 이름</param>
        /// <param name="icon">클래스 아이콘, 없으면 숨김</param>
        public void SetClass(string className, Sprite icon)
        {
            classNameText.text = className;
            classIcon.sprite = icon;
            classIcon.enabled = icon != null;
        }

        /// <summary>목록 끝에 그룹 제목을 붙인다.</summary>
        /// <param name="title">그룹 이름</param>
        public void AddGroup(string title)
        {
            TMP_Text group = Instantiate(groupTitlePrefab, listContent);
            group.text = title;
        }

        /// <summary>목록 끝에 스탯 줄을 붙인다.</summary>
        /// <param name="type">줄이 맡을 스탯</param>
        /// <param name="label">표시 이름</param>
        public void AddRow(EStatType type, string label)
        {
            StatRowView row = Instantiate(rowPrefab, listContent);
            row.SetLabel(label);
            rows[type] = row;
        }

        /// <summary>그 스탯 줄의 값을 바꾼다. 줄이 없으면 무시한다.</summary>
        /// <param name="type">바뀐 스탯</param>
        /// <param name="value">형식을 맞춘 값 글자</param>
        public void SetValue(EStatType type, string value)
        {
            if (rows.TryGetValue(type, out StatRowView row)) row.SetValue(value);
        }
    }
}
