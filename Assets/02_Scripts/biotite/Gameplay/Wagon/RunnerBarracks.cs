using System.Collections.Generic;
using RunSystem;
using UnityEngine;

namespace WagonSystem
{
    // 막사 부품 하나, 싸우는 중이면 쿨타임마다 호위병을 마차 옆 자리에 부르고 시간이 끝난 호위병을 치운다 (동시에 1+레벨명)
    public class RunnerBarracks : MonoBehaviour
    {
        private RunnerEscort escortPrefab;
        private PlacedPart part;
        private BarracksCardData card;
        private IReadOnlyList<RunnerEnemy> enemies;
        private Transform[] guardPoints;   // 호위병이 지킬 자리 (마차 앞 양옆)
        private readonly List<RunnerEscort> alive = new List<RunnerEscort>();

        private readonly List<EquipmentStat> stats = new List<EquipmentStat>();
        private double wagonAttack;
        private bool active;
        private float cooldown;

        /// <summary>막사 부품·호위병 원본·노릴 적·지킬 자리를 받는다.</summary>
        /// <param name="placedPart">막사 부품</param>
        /// <param name="prefab">호위병 원본</param>
        /// <param name="targets">노릴 적 목록</param>
        /// <param name="points">지킬 자리</param>
        public void Init(PlacedPart placedPart, RunnerEscort prefab, IReadOnlyList<RunnerEnemy> targets, Transform[] points)
        {
            part = placedPart;
            card = (BarracksCardData)placedPart.Data;
            escortPrefab = prefab;
            enemies = targets;
            guardPoints = points;
        }

        /// <summary>호위병에 걸 공격력과 스탯을 정하고 살아 있는 호위병에 바로 건다.</summary>
        /// <param name="attack">마차 공격력</param>
        /// <param name="bonuses">막사 자기 스탯·이웃 보너스·강화</param>
        public void Configure(double attack, IReadOnlyList<EquipmentStat> bonuses)
        {
            wagonAttack = attack;
            stats.Clear();
            stats.AddRange(bonuses);
            foreach (RunnerEscort escort in alive) escort.Configure(wagonAttack, stats);
        }

        /// <summary>싸울지 정한다. 멈추면 호위병을 모두 치운다.</summary>
        /// <param name="on">싸울지</param>
        public void SetActive(bool on)
        {
            active = on;
            cooldown = 0f;
            if (!on) ClearAll();
        }

        /// <summary>시간이 끝난 호위병을 치우고, 싸우는 중이면 쿨타임마다 자리가 남았을 때 하나를 부른다.</summary>
        private void Update()
        {
            for (int i = alive.Count - 1; i >= 0; i--)
            {
                if (alive[i] != null && !alive[i].Expired) continue;
                if (alive[i] != null) Destroy(alive[i].gameObject);
                alive.RemoveAt(i);
            }
            if (!active) return;
            cooldown -= Time.deltaTime;
            if (cooldown > 0f || alive.Count >= part.MaxUnits) return;
            cooldown = card.UnitCooldown;
            Spawn();
        }

        /// <summary>구독할 것 없이 호위병만 치운다.</summary>
        private void OnDestroy()
        {
            ClearAll();
        }

        /// <summary>비어 있는 차례의 자리에 호위병 하나를 만들고 스탯을 건다.</summary>
        private void Spawn()
        {
            Transform point = guardPoints[alive.Count % guardPoints.Length];
            RunnerEscort escort = Instantiate(escortPrefab, point.position, point.rotation);
            BuildBody(escort.transform);
            escort.Init(card.UnitAttack, enemies, point, card.UnitRange, card.UnitLifetime);
            escort.Configure(wagonAttack, stats);
            alive.Add(escort);
        }

        /// <summary>호위병 임시 모형(몸통·머리)을 막사 색으로 만든다.</summary>
        /// <param name="root">호위병</param>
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

        /// <summary>살아 있는 호위병을 모두 없앤다.</summary>
        private void ClearAll()
        {
            foreach (RunnerEscort escort in alive) if (escort != null) Destroy(escort.gameObject);
            alive.Clear();
        }
    }
}
