using Cysharp.Threading.Tasks;

namespace Customer
{
    // 손님 한 명의 요청, 종류마다 문구·수락 조건·수락했을 때 할 일이 다르다
    public abstract class CustomerRequest
    {
        public abstract string Text { get; }
        public virtual string AcceptLabel => "수락";
        public virtual string DeclineLabel => "거절";
        public virtual string BlockedReason => "조건 부족";   // 수락할 수 없을 때 수락 칸에 띄울 문구

        /// <summary>지금 진행 데이터로 수락할 수 있는지 반환한다.</summary>
        /// <param name="progress">플레이어 진행 데이터</param>
        /// <returns>수락할 수 있으면 true</returns>
        public abstract bool CanAccept(PlayerProgress progress);

        /// <summary>수락한 요청을 처리한다 (재화 이동과 연출).</summary>
        /// <param name="context">창구가 넘겨주는 진행 데이터·연출 도구</param>
        /// <returns>연출까지 끝나면 완료되는 작업</returns>
        public abstract UniTask Accept(CustomerContext context);
    }
}
