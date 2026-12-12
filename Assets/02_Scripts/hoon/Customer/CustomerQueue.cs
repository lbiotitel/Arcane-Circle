namespace Customer
{
    // 하루 손님 수와 영업 여부, 낮에 열 때마다 하루 손님 수로 다시 채운다
    public class CustomerQueue
    {
        public int Total { get; }
        public int Remaining { get; private set; }
        public bool IsOpen { get; private set; }

        /// <summary>하루 손님 수를 정하고 닫힌 상태로 만든다.</summary>
        /// <param name="total">하루 손님 수</param>
        public CustomerQueue(int total)
        {
            Total = total;
        }

        /// <summary>영업을 열거나 닫는다. 닫혀 있다가 열면 하루 손님 수로 채운다.</summary>
        /// <param name="open">열지</param>
        public void SetOpen(bool open)
        {
            if (open && !IsOpen)
            {
                Remaining = Total;
            }
            IsOpen = open;
        }

        /// <summary>열려 있고 남은 손님이 있으면 한 명 받는다.</summary>
        /// <returns>받았으면 true</returns>
        public bool TryTakeNext()
        {
            if (!IsOpen || Remaining <= 0)
            {
                return false;
            }
            Remaining--;
            return true;
        }
    }
}
