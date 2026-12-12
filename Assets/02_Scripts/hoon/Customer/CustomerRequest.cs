namespace Customer
{
    // 손님 한 명의 요청, 종류마다 문구와 수락 조건이 다르다
    public abstract class CustomerRequest
    {
        public abstract string Text { get; }

        /// <summary>지금 진행 데이터로 수락할 수 있는지 반환한다.</summary>
        /// <param name="progress">플레이어 진행 데이터</param>
        /// <returns>수락할 수 있으면 true</returns>
        public abstract bool CanAccept(PlayerProgress progress);
    }
}
