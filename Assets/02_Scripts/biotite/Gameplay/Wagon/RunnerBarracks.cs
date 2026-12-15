using System.Collections.Generic;
using Combat;
using Stats;
using UnityEngine;

namespace WagonSystem
{
    // 막사 부품 하나, 싸우는 중이면 쿨타임마다 막사 아래 땅에 작은 병사를 내보내 상대 진영으로 진군시키고, 시간이 끝나거나 쓰러진 병사를 치운다 (동시에 1+레벨명)
    public class RunnerBarracks : MonoBehaviour
    {
        private RunnerEscort escortPrefab;
        private PlacedPart part;
        private BarracksCardData card;
        private IReadOnlyList<Entity> hostiles;   // 상대 진영 전투원
        private List<Entity> allies;              // 우리 진영 전투원, 살아 있는 병사를 넣고 뺀다
        private readonly List<RunnerEscort> alive = new List<RunnerEscort>();

        private readonly List<EquipmentStat> stats = new List<EquipmentStat>();
        private double wagonAttack;
        private bool active;
        private float cooldown;

        /// <summary>막사 부품·병사 원본·노릴 상대·우리 진영 목록을 받는다.</summary>
        /// <param name="placedPart">막사 부품</param>
        /// <param name="prefab">병사 원본</param>
        /// <param name="targets">노릴 상대 전투원 목록</param>
        /// <param name="team">우리 진영 전투원 목록, 병사를 넣고 뺀다</param>
        public void Init(PlacedPart placedPart, RunnerEscort prefab, IReadOnlyList<Entity> targets, List<Entity> team)
        {
            part = placedPart;
            card = (BarracksCardData)placedPart.Data;
            escortPrefab = prefab;
            hostiles = targets;
            allies = team;
        }

        /// <summary>병사에 걸 공격력과 스탯을 정하고 살아 있는 병사에 바로 건다.</summary>
        /// <param name="attack">마차 공격력</param>
        /// <param name="bonuses">막사 자기 스탯·이웃 보너스</param>
        public void Configure(double attack, IReadOnlyList<EquipmentStat> bonuses)
        {
            wagonAttack = attack;
            stats.Clear();
            stats.AddRange(bonuses);
            foreach (RunnerEscort escort in alive) escort.Configure(wagonAttack, stats);
        }

        /// <summary>지금 내보낼 병사의 스탯을 미리 계산한다 (툴팁용).</summary>
        /// <returns>병사 스탯</returns>
        public StatContainer PreviewUnitStats()
        {
            return RunnerEscort.PreviewStats(wagonAttack, stats);
        }

        /// <summary>싸울지 정한다. 멈추면 병사를 모두 치운다.</summary>
        /// <param name="on">싸울지</param>
        public void SetActive(bool on)
        {
            active = on;
            cooldown = 0f;
            if (!on) ClearAll();
        }

        /// <summary>시간이 끝나거나 쓰러진 병사를 치우고, 싸우는 중이면 쿨타임마다 자리가 남았을 때 하나를 부른다.</summary>
        private void Update()
        {
            for (int i = alive.Count - 1; i >= 0; i--)
            {
                if (alive[i] != null && !alive[i].Expired) continue;
                Remove(alive[i]);
                alive.RemoveAt(i);
            }
            if (!active) return;
            cooldown -= Time.deltaTime;
            if (cooldown > 0f || alive.Count >= part.MaxUnits) return;
            cooldown = card.UnitCooldown;
            Spawn();
        }

        /// <summary>구독할 것 없이 병사만 치운다.</summary>
        private void OnDestroy()
        {
            ClearAll();
        }

        /// <summary>막사 아래 땅에 병사 하나를 만들어 스탯을 걸고 우리 진영에 넣는다.</summary>
        private void Spawn()
        {
            Vector3 ground = transform.position;
            ground.y = 0f;
            RunnerEscort escort = Instantiate(escortPrefab, ground, transform.rotation);
            escort.SetLook(card.UnitAnimator);
            if (card.UnitAnimator == null) BuildBody(escort.transform);
            escort.Init(card.UnitAttack, hostiles, card.UnitRange, card.UnitLifetime);
            escort.Configure(wagonAttack, stats);
            alive.Add(escort);
            allies?.Add(escort);
        }

        /// <summary>병사를 우리 진영에서 빼고 없앤다.</summary>
        /// <param name="escort">없앨 병사, 이미 없어졌으면 null</param>
        private void Remove(RunnerEscort escort)
        {
            allies?.Remove(escort);
            if (escort != null) Destroy(escort.gameObject);
        }

        /// <summary>병사 임시 모형(몸통·머리)을 막사 색으로 만든다.</summary>
        /// <param name="root">병사</param>
        private void BuildBody(Transform root)
        {
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", part.Data.Color);
            CreatePart(PrimitiveType.Capsule, root, new Vector3(0f, 0.5f, 0f), new Vector3(0.45f, 0.5f, 0.45f), block);
            CreatePart(PrimitiveType.Sphere, root, new Vector3(0f, 1.15f, 0f), Vector3.one * 0.35f, block);
        }

        /// <summary>충돌체 없는 기본 도형 하나를 만든다.</summary>
        /// <param name="type">도형</param>
        /// <param name="parent">부모</param>
        /// <param name="position">로컬 위치</param>
        /// <param name="scale">크기</param>
        /// <param name="block">색</param>
        private static void CreatePart(PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, MaterialPropertyBlock block)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().SetPropertyBlock(block);
        }

        /// <summary>살아 있는 병사를 모두 없앤다.</summary>
        private void ClearAll()
        {
            foreach (RunnerEscort escort in alive) Remove(escort);
            alive.Clear();
        }
    }
}
