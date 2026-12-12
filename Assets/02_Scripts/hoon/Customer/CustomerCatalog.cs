using System.Collections.Generic;
using Items;

namespace Customer
{
    // 요청 출처들이 함께 쓰는 아이템 목록 (데이터 로드 후 창구가 만든다)
    public class CustomerCatalog
    {
        public IReadOnlyList<SpellBookData> Books { get; }

        /// <summary>손님이 팔 수 있는 마법서 목록으로 만든다.</summary>
        /// <param name="books">마법서 목록</param>
        public CustomerCatalog(IReadOnlyList<SpellBookData> books)
        {
            Books = books;
        }
    }
}
