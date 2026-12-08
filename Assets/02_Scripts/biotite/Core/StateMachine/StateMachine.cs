using System;
using System.Collections.Generic;

namespace StateMachineSystem
{
    // 등록된 상태 중 하나를 현재 상태로 돌린다, 상태가 자기 안에 상태 머신을 가지면 계층(HFSM)이 된다
    public class StateMachine
    {
        private readonly Dictionary<Type, State> states = new Dictionary<Type, State>();

        public State Current { get; private set; }

        /// <summary>처음 상태를 등록하고 현재 상태로 들어간다.</summary>
        /// <param name="initialState">처음 상태</param>
        public StateMachine(State initialState)
        {
            AddState(initialState);
            Current = initialState;
            Current.Enter();
        }

        /// <summary>전환할 수 있는 상태를 등록한다. 타입마다 하나씩 둔다.</summary>
        /// <param name="state">등록할 상태</param>
        public void AddState(State state)
        {
            states[state.GetType()] = state;
        }

        /// <summary>T 타입 상태로 바꾼다. 이미 그 상태면 아무것도 하지 않는다.</summary>
        public void ChangeState<T>() where T : State
        {
            if (Current is T)
            {
                return;
            }
            if (!states.TryGetValue(typeof(T), out State next))
            {
                Logger.LogError($"[StateMachine] {typeof(T).Name} is not registered.");
                return;
            }
            Current.Exit();
            Current = next;
            Current.Enter();
        }

        /// <summary>현재 상태를 돌린다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        public void UpdateState(float deltaTime)
        {
            Current.Update(deltaTime);
        }
    }
}
