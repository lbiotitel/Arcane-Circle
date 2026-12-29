using System.Collections.Generic;
using CastleSystem;
using UnityEngine;

namespace RunSystem
{
    // 대결 시작 효과의 연출: 병사가 나오기 전에 걸린 효과를 기억해 두었다가, 줄을 다 서면 기물에서 대상에게 빛 구슬을 날린다
    public class StartBlessings
    {
        private const int MAX_ORBS = 12;             // 한 능력이 날리는 구슬 수, 받을 병사가 더 많으면 나눠 맡는다
        private const float ORB_HEIGHT = 0.6f;       // 구슬이 나오는 기물 위 높이 (m)
        private const float TARGET_HEIGHT = 0.3f;    // 구슬이 닿는 몸의 높이 (m)

        private static readonly Color[] colors =     // EBlessing 순서
        {
            new Color(1f, 0.82f, 0.3f),
            new Color(0.45f, 0.8f, 1f),
            new Color(1f, 0.3f, 0.25f),
            new Color(0.72f, 0.4f, 1f),
        };

        private readonly BlessingOrb prefab;
        private readonly List<(EBlessing blessing, TriggerContext context)> blessings = new List<(EBlessing blessing, TriggerContext context)>();   // 보일 시작 효과

        /// <summary>날릴 구슬을 받는다.</summary>
        /// <param name="prefab">구슬 프리팹</param>
        public StartBlessings(BlessingOrb prefab)
        {
            this.prefab = prefab;
        }

        /// <summary>대결을 시작할 때 바로 낸 능력이면 기억한다.</summary>
        /// <param name="ability">효과를 낸 능력</param>
        /// <param name="context">발동 정보</param>
        public void Remember(TriggerAbility ability, TriggerContext context)
        {
            if (ability.IsStart && ability.Delay <= 0f) blessings.Add((ability.Effects[0].Blessing, context));
        }

        /// <summary>기억한 것을 버린다.</summary>
        public void Clear()
        {
            blessings.Clear();
        }

        /// <summary>기억한 효과마다 기물을 들썩이고 받을 대상에게 구슬을 날린다.</summary>
        public void Play()
        {
            foreach ((EBlessing blessing, TriggerContext context) in blessings)
            {
                PartBody owner = context.OwnerBody;
                if (owner == null) continue;
                CastleAnimationController.PlayTrigger(owner);
                Launch(owner, FindReceivers(blessing, context), colors[(int)blessing]);
            }
            Clear();
        }

        /// <summary>대상들을 구슬에 나눠 맡겨 날린다.</summary>
        /// <param name="owner">효과를 준 기물</param>
        /// <param name="receivers">받을 대상</param>
        /// <param name="color">구슬 색</param>
        private void Launch(PartBody owner, List<Component> receivers, Color color)
        {
            int count = Mathf.Min(MAX_ORBS, receivers.Count);
            for (int i = 0; i < count; i++)
            {
                List<Component> group = new List<Component>();
                for (int j = i; j < receivers.Count; j += count) group.Add(receivers[j]);
                BlessingOrb orb = Object.Instantiate(prefab, owner.transform.position + Vector3.up * ORB_HEIGHT, Quaternion.identity);
                orb.Fly(FindHeart(group[0]), color, landed => Bless(landed, group));
            }
        }

        /// <summary>구슬이 맡은 대상마다 빛을 터뜨리고 튀게 한다.</summary>
        /// <param name="orb">닿은 구슬</param>
        /// <param name="receivers">받을 대상</param>
        private static void Bless(BlessingOrb orb, List<Component> receivers)
        {
            foreach (Component receiver in receivers)
            {
                if (receiver == null) continue;   // 나는 동안 대결이 끝나 사라졌다
                orb.Burst(FindHeart(receiver));
                if (receiver.TryGetComponent(out UnitVisual visual)) visual.PlayBlessed();
                else if (receiver is PartBody body) CastleAnimationController.PlayTrigger(body);
            }
        }

        /// <summary>효과를 받는 병사나 기물을 모은다.</summary>
        /// <param name="blessing">효과의 모습</param>
        /// <param name="context">발동 정보</param>
        /// <returns>받을 대상</returns>
        private static List<Component> FindReceivers(EBlessing blessing, TriggerContext context)
        {
            List<Component> receivers = new List<Component>();
            if (blessing == EBlessing.Curse) receivers.AddRange(context.Hostile.Army.FindFrontUnits());
            else if (blessing != EBlessing.Power) receivers.AddRange(context.CastleController.Army.Alive);
            else foreach (PartBody body in context.Targets) AddHolders(body, context, receivers);
            return receivers;
        }

        /// <summary>기물이 내보낸 병사를, 병사가 없으면 그 기물을 더한다 (자기에게 준 효과는 기물이 들썩이는 것으로 보인다).</summary>
        /// <param name="body">효과를 받은 기물</param>
        /// <param name="context">발동 정보</param>
        /// <param name="receivers">더할 목록</param>
        private static void AddHolders(PartBody body, TriggerContext context, List<Component> receivers)
        {
            int before = receivers.Count;
            foreach (Unit unit in context.CastleController.Army.Alive) if (unit.Part == body.Part) receivers.Add(unit);
            if (receivers.Count == before && body.Part != context.Owner) receivers.Add(body);
        }

        /// <summary>구슬이 닿을 몸 가운데를 구한다.</summary>
        /// <param name="receiver">받을 대상</param>
        /// <returns>자리</returns>
        private static Vector3 FindHeart(Component receiver)
        {
            return receiver.transform.position + Vector3.up * TARGET_HEIGHT;
        }
    }
}
