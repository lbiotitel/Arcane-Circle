namespace Shop
{
    // 상점 3D 텍스트에 쓰는 표시 형식
    public static class ShopFormat
    {
        /// <summary>가격을 "1,234G" 형식으로 바꾼다.</summary>
        /// <param name="price">가격</param>
        /// <returns>표시할 문자열</returns>
        public static string Price(double price)
        {
            return $"{price:N0}G";
        }
    }
}
