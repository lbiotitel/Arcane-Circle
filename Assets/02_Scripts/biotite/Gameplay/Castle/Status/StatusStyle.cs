namespace CastleSystem
{
    // 상태이상의 이름 (데이터를 읽는다)
    public static class StatusStyle
    {
        /// <summary>상태이상의 이름을 데이터에서 읽는다.</summary>
        /// <param name="status">상태이상 종류</param>
        /// <returns>이름</returns>
        public static string GetName(EStatus status)
        {
            return StatusFactory.Get(status).DisplayName;
        }
    }
}
