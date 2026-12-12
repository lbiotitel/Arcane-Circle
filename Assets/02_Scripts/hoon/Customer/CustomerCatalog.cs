using System.Collections.Generic;
using Items;

namespace Customer
{
    // 요청 출처들이 함께 쓰는 아이템 목록 (데이터 로드 후 창구가 만든다)
    public class CustomerCatalog
    {
        public IReadOnlyList<SpellBookData> Books { get; }
        public IReadOnlyList<LootData> Loots { get; }

        /// <summary>손님이 팔 마법서 목록과 사 갈 전리품 목록으로 만든다.</summary>
        /// <param name="books">마법서 목록</param>
        /// <param name="loots">전리품 목록</param>
        public CustomerCatalog(IReadOnlyList<SpellBookData> books, IReadOnlyList<LootData> loots)
        {
            Books = books;
            Loots = loots;
        }
    }
}
