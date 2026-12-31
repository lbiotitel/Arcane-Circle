using System;
using System.Collections.Generic;

namespace CastleSystem
{
    // 대상 하나에 걸려 있는 상태이상 한 종류: 자기 데이터로 시간·겹·도트를 처리한다
    public class StatusInstance
    {
        public StatusData Data { get; }
        public float Remaining { get; private set; }
        public int Stacks { get; private set; }
        public double DotScale { get; private set; }   // 도트 피해에 곱할 배율 (건 기물의 수치 배율)
        public object Source { get; private set; }
        public bool IsActive => Remaining > 0f;

        private readonly List<(object giver, double strength, float remaining)> shares = new List<(object giver, double strength, float remaining)>();   // 준 스킬마다의 몫
        public double Strength { get; private set; }   // 스탯 변화에 곱할 세기, 몫의 합

        public double Pending { get; private set; }   // 아직 피해로 주지 않은 도트의 양 (배율 × 겹 × 초)

        /// <summary>데이터를 정해 빈 상태로 만든다.</summary>
        /// <param name="data">상태이상 데이터</param>
        public StatusInstance(StatusData data)
        {
            Data = data;
        }

        /// <summary>겹을 더하고 시간을 늘리며 더 센 도트 배율과 건 기물, 준 스킬의 몫을 남긴다.</summary>
        /// <param name="stacks">더할 겹</param>
        /// <param name="dotScale">도트 피해에 곱할 배율</param>
        /// <param name="source">건 기물</param>
        /// <param name="duration">지속 시간 (초), 0 이하면 데이터를 따른다</param>
        /// <param name="maxStacks">거는 쪽이 늘린 최대 겹, 데이터보다 작으면 데이터를 따른다</param>
        /// <param name="strength">스탯 변화에 곱할 세기</param>
        /// <param name="giver">준 스킬, 같은 스킬끼리는 겹치지 않는다</param>
        /// <returns>새로 걸리거나 겹·세기가 바뀌었는지 (시간만 채웠으면 false)</returns>
        public bool Add(int stacks, double dotScale, object source, float duration, int maxStacks, double strength, object giver)
        {
            float time = duration > 0f ? duration : Data.Duration;
            if (!TryShare(giver, strength, time)) return false;
            bool isRefresh = IsActive;
            int previousStacks = Stacks;
            double previousStrength = Strength;
            if (!IsActive) Stacks = 0;
            DotScale = IsActive ? Math.Max(DotScale, dotScale) : dotScale;
            Stacks = Data.MaxStacks > 0 ? Math.Min(Math.Max(Data.MaxStacks, maxStacks), Stacks + stacks) : Stacks + stacks;
            Remaining = Math.Max(Remaining, time);
            Source = source;
            SumStrength();
            return !isRefresh || Stacks != previousStacks || Strength != previousStrength;
        }

        /// <summary>준 스킬의 몫을 적거나 시간을 다시 채운다 (같은 스킬의 더 센 몫이 남아 있으면 그대로 둔다).</summary>
        /// <param name="giver">준 스킬</param>
        /// <param name="strength">세기</param>
        /// <param name="time">지속 시간 (초)</param>
        /// <returns>적었는지</returns>
        private bool TryShare(object giver, double strength, float time)
        {
            int index = shares.FindIndex(share => share.giver == giver);
            if (index < 0)
            {
                shares.Add((giver, strength, time));
                return true;
            }
            (object _, double strength, float remaining) previous = shares[index];
            if (previous.strength > strength) return false;
            shares[index] = (giver, strength, previous.strength == strength ? Math.Max(previous.remaining, time) : time);
            return true;
        }

        /// <summary>남은 몫의 세기를 더한다.</summary>
        private void SumStrength()
        {
            Strength = 0d;
            foreach ((object _, double strength, float _) in shares) Strength += strength;
        }

        /// <summary>시간을 흘려보내고 끝난 몫을 빼며 그동안의 도트를 쌓는다.</summary>
        /// <param name="deltaTime">흐른 시간 (초)</param>
        public void Tick(float deltaTime)
        {
            if (!IsActive) return;
            if (Data.IsDamageOverTime) Pending += DotScale * Stacks * Math.Min(deltaTime, Remaining);
            Remaining -= deltaTime;
            for (int i = 0; i < shares.Count; i++) shares[i] = (shares[i].giver, shares[i].strength, shares[i].remaining - deltaTime);
            if (shares.RemoveAll(share => share.remaining <= 0f) > 0) SumStrength();
            if (!IsActive) Stacks = 0;
        }

        /// <summary>쌓인 도트의 양을 꺼내고 비운다.</summary>
        /// <returns>꺼낸 양, 데이터의 1초 피해를 곱해 쓴다</returns>
        public double TakePending()
        {
            double pending = Pending;
            Pending = 0d;
            return pending;
        }

        /// <summary>걸린 것을 없앤다 (이미 쌓인 피해는 남는다).</summary>
        public void Clear()
        {
            Remaining = 0f;
            Stacks = 0;
            shares.Clear();
        }
    }
}
