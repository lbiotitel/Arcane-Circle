using System.Linq;
using UnityEngine;

namespace UISystem
{
    // 툴팁 구역의 종류, 바탕색과 놓는 순서를 정한다
    public enum ETooltipBlock
    {
        Effect,
        Stat,
        Received,
        Fusion,  // 이 기물로 하는 합체와 만드는 법
        Keyword,
        Unit,    // 막사가 부르는 병사의 능력치, 여기부터는 본문 옆 상자에 그린다
        Skill,   // 그 병사의 스킬과 스킬에 나온 낱말 설명
    }

    // 툴팁 구역 하나에 쓸 글: 제목, 왼쪽 글, 같은 줄 수의 오른쪽 값
    public readonly struct TooltipBlock
    {
        private const int ALL_ROWS = int.MaxValue;

        public readonly ETooltipBlock Kind;
        public readonly string Title;
        public readonly string Body;
        public readonly string Values;
        public readonly Sprite Icon;   // 구역 옆에 띄울 그림 (막사 병사), 없으면 null

        private readonly int briefRows;   // 평소에 보일 줄 수, 나머지는 자세히 볼 때만 보인다
        public bool IsShownBriefly => briefRows > 0;                             // 평소에도 보이는 구역인지
        public bool HasDetail => briefRows < Body.Count(letter => letter == '\n') + 1;   // 자세히 봐야 나오는 줄이 있는지

        /// <summary>구역 글을 묶는다.</summary>
        /// <param name="kind">구역 종류</param>
        /// <param name="title">제목, 없으면 빈 글</param>
        /// <param name="body">왼쪽 글</param>
        /// <param name="values">오른쪽 값, 없으면 빈 글</param>
        /// <param name="icon">옆에 띄울 그림, 없으면 null</param>
        /// <param name="briefRows">평소에 보일 줄 수, 0이면 자세히 볼 때만 보인다</param>
        public TooltipBlock(ETooltipBlock kind, string title, string body, string values = "", Sprite icon = null, int briefRows = ALL_ROWS)
        {
            this.briefRows = briefRows;
            Icon = icon;
            Kind = kind;
            Title = title;
            Body = body;
            Values = values;
        }

        /// <summary>평소에 보일 줄만 남긴다.</summary>
        /// <returns>짧은 구역</returns>
        public TooltipBlock Shorten()
        {
            return HasDetail ? new TooltipBlock(Kind, Title, FirstRows(Body, briefRows), FirstRows(Values, briefRows), Icon) : this;
        }

        /// <summary>글의 앞줄만 남긴다.</summary>
        /// <param name="text">글</param>
        /// <param name="count">남길 줄 수</param>
        /// <returns>앞줄</returns>
        private static string FirstRows(string text, int count)
        {
            return string.Join("\n", text.Split('\n').Take(count));
        }
    }
}
