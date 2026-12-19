using System.Collections.Generic;
using RunSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WagonSystem;

namespace UISystem
{
    // 대결 중 우리 기물이 발동할 때마다 왼쪽 아래에 한 줄씩 적고(잠깐 사이 같은 내용은 x3처럼 묶는다), 시간이 지나면 먼저 적은 줄부터 지운다 (DuelState가 직접 부른다)
    public class DuelLogUI : MonoBehaviour
    {
        // 보이는 줄 하나
        private class Row
        {
            public TMP_Text label;
            public string text;    // 횟수를 뺀 내용, 같은지 비교한다
            public float start;    // 처음 적힌 때
            public int count;      // 묶은 횟수
        }

        private const float FADE_TIME = 0.5f;   // 사라지기 직전 흐려지는 시간 (초)

        [SerializeField] private Image background;       // 적힌 줄이 있을 때만 켜는 바탕
        [SerializeField] private TMP_Text rowTemplate;   // 꺼 둔 줄 원본

        [SerializeField, Min(1)] private int maxRows = 10;           // 한 번에 보일 줄 수, 넘치면 먼저 적은 줄부터 지운다
        [SerializeField, Min(0.5f)] private float showTime = 4f;   // 한 줄이 보이는 시간 (초)
        [SerializeField, Min(0f)] private float mergeTime = 2f;    // 처음 적힌 때부터 같은 내용을 한 줄로 묶는 시간 (초)

        private readonly List<Row> rows = new List<Row>();   // 보이는 줄, 먼저 적은 것부터
        private readonly Stack<TMP_Text> spares = new Stack<TMP_Text>();   // 다시 쓸 줄

        private RunnerDuel duel;

        /// <summary>창을 비우고 대결의 기물 발동을 받기 시작한다.</summary>
        /// <param name="target">보여 줄 대결</param>
        public void Show(RunnerDuel target)
        {
            Hide();
            duel = target;
            duel.OnPartActed += HandlePartActed;
            rowTemplate.gameObject.SetActive(false);
            background.enabled = false;
            gameObject.SetActive(true);
        }

        /// <summary>구독을 풀고 줄을 모두 지운 뒤 숨긴다.</summary>
        public void Hide()
        {
            Release();
            while (rows.Count > 0) RemoveFirst();
            gameObject.SetActive(false);
        }

        /// <summary>구독을 푼다.</summary>
        private void OnDestroy()
        {
            Release();
        }

        /// <summary>시간이 다 된 줄을 지우고 곧 사라질 줄을 흐리게 한다 (대결을 멈추면 같이 멈춘다).</summary>
        private void Update()
        {
            while (rows.Count > 0 && rows[0].start + showTime <= Time.time) RemoveFirst();
            foreach (Row row in rows) row.label.alpha = Mathf.Clamp01((row.start + showTime - Time.time) / FADE_TIME);
            background.enabled = rows.Count > 0;
        }

        /// <summary>발동한 기물을 맨 아래 줄에 적는다, 조금 전에 같은 내용을 적었으면 그 줄의 횟수만 올린다.</summary>
        /// <param name="part">발동한 기물</param>
        /// <param name="ability">발동한 능력, 포탑 공격이나 부대 출전이면 null</param>
        private void HandlePartActed(PlacedPart part, PieceAbility ability)
        {
            string text = $"<color=#{ColorUtility.ToHtmlStringRGB(GradeStyle.GetColor(part.Data.Grade))}>{part.Data.DisplayName}</color> 발동  {Describe(part.Data, ability)}";
            Row same = rows.Find(row => row.text == text && Time.time - row.start < mergeTime);
            if (same != null)
            {
                same.count++;
                same.label.text = $"{text}  x{same.count}";
                return;
            }
            if (rows.Count >= maxRows) RemoveFirst();
            TMP_Text label = spares.Count > 0 ? spares.Pop() : Instantiate(rowTemplate, rowTemplate.transform.parent);
            label.text = text;
            label.alpha = 1f;
            label.transform.SetAsLastSibling();
            label.gameObject.SetActive(true);
            rows.Add(new Row { label = label, text = text, start = Time.time, count = 1 });
        }

        /// <summary>발동한 효과를 쓴다.</summary>
        /// <param name="data">기물</param>
        /// <param name="ability">발동한 능력, 없으면 null</param>
        /// <returns>키워드를 아이콘으로 바꾼 글</returns>
        private static string Describe(WagonPartData data, PieceAbility ability)
        {
            if (ability != null) return KeywordText.WithIcons(AbilityText.ShortEffect(ability, data));
            return data.Kind == EWagonPartKind.Turret ? "공격" : "부대 출전";
        }

        /// <summary>가장 먼저 적은 줄을 숨기고 다시 쓸 줄로 돌린다.</summary>
        private void RemoveFirst()
        {
            TMP_Text label = rows[0].label;
            rows.RemoveAt(0);
            label.gameObject.SetActive(false);
            spares.Push(label);
        }

        /// <summary>대결 구독을 푼다.</summary>
        private void Release()
        {
            if (duel != null) duel.OnPartActed -= HandlePartActed;
            duel = null;
        }
    }
}
