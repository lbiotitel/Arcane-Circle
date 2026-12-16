namespace UISystem
{
    // 툴팁 구역의 종류, 바탕색과 놓는 순서를 정한다
    public enum ETooltipBlock
    {
        Effect,
        Stat,
        Received,
        Keyword,
    }

    // 툴팁 구역 하나에 쓸 글: 제목, 왼쪽 글, 같은 줄 수의 오른쪽 값
    public readonly struct TooltipBlock
    {
        public readonly ETooltipBlock Kind;
        public readonly string Title;
        public readonly string Body;
        public readonly string Values;

        /// <summary>구역 글을 묶는다.</summary>
        /// <param name="kind">구역 종류</param>
        /// <param name="title">제목, 없으면 빈 글</param>
        /// <param name="body">왼쪽 글</param>
        /// <param name="values">오른쪽 값, 없으면 빈 글</param>
        public TooltipBlock(ETooltipBlock kind, string title, string body, string values = "")
        {
            Kind = kind;
            Title = title;
            Body = body;
            Values = values;
        }
    }
}
