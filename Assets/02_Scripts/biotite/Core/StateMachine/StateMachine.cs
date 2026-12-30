using System;
using System.Collections.Generic;

namespace StateMachineSystem
{
    // 등록된 상태 중 하나를 현재 상태로 돌린다, 상태가 자기 안에 상태 머신을 가지면 계층(HFSM)이 된다
    public class StateMachine
    {
        private readonly Dictionary<Type, State> states = new Dictionary<Type, State>();

        public State Current { get; private set; }

        public event Action OnChanged;   // 새 상태에 들어간 뒤

        /// <summary>처음 상태를 등록하고 현재 상태로 들어간다.</summary>
        /// <param name="initialState">처음 상태</param>
        public StateMachine(State initialState)
        {
            AddState(initialState);
            Current = initialState;
            Current.Enter();
        }

        /// <summary>전환할 수 있는 상태를 등록한다. 타입마다 하나씩 두고, 물려받은 상태는 부모 자리도 대신한다.</summary>
        /// <param name="state">등록할 상태</param>
        public void AddState(State state)
        {
            for (Type type = state.GetType(); type != typeof(State); type = type.BaseType) states[type] = state;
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
            OnChanged?.Invoke();
        }
    }
}
