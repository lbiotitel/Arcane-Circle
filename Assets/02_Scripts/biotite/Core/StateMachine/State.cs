namespace StateMachineSystem
{
    // 상태 머신의 상태, 들어올 때·나갈 때·매 프레임 동작을 정의한다
    public abstract class State
    {
        /// <summary>상태에 들어올 때 호출된다.</summary>
        public virtual void Enter()
        {
        }

        /// <summary>상태에서 나갈 때 호출된다.</summary>
        public virtual void Exit()
        {
        }

        /// <summary>상태가 활성인 동안 매 프레임 호출된다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        public virtual void Update(float deltaTime)
        {
        }
    }
}
