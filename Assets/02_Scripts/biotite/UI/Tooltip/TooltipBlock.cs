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
        public readonly ETooltipBlock Kind;
        public readonly string Title;
        public readonly string Body;
        public readonly string Values;
        public readonly Sprite Icon;   // 구역 옆에 띄울 그림 (막사 병사), 없으면 null

        /// <summary>구역 글을 묶는다.</summary>
        /// <param name="kind">구역 종류</param>
        /// <param name="title">제목, 없으면 빈 글</param>
        /// <param name="body">왼쪽 글</param>
        /// <param name="values">오른쪽 값, 없으면 빈 글</param>
        /// <param name="icon">옆에 띄울 그림, 없으면 null</param>
        public TooltipBlock(ETooltipBlock kind, string title, string body, string values = "", Sprite icon = null)
        {
            Icon = icon;
            Kind = kind;
            Title = title;
            Body = body;
            Values = values;
        }
    }
}
