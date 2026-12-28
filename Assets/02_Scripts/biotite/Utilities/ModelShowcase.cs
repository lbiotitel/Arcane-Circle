using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using ResourceSystem;
using RunSystem;
using Skills;
using Stats;
using TMPro;
using UnityEngine;

namespace WagonSystem
{
    // 모델 씬: 기물 데이터를 모두 불러와 종족마다 한 줄로 늘어놓고, 막사 옆에는 과녁을 때리는 병사를, 포탑 앞에는 과녁을 둔다
    public class ModelShowcase : MonoBehaviour
    {
        private const float SLOT_MIN = 2.6f;        // 기물 한 자리의 최소 폭 (m)
        private const float SLOT_GAP = 1.2f;        // 기물 사이 여백 (m)
        private const float ROW_GAP = 8f;           // 종족 줄 사이 (m)
        private const float UNIT_GAP = 0.9f;        // 막사 옆 병사까지 거리 (m)
        private const float AIR_HEIGHT = 1.4f;      // 공중군을 띄울 높이, 전투와 같다 (m)
        private const float TARGET_DISTANCE = 3f;   // 포탑·원거리 병사와 과녁 사이 거리 (m)
        private const float MELEE_DISTANCE = 0.6f;  // 근접 병사와 과녁 사이 거리 (m)
        private const float LABEL_SIZE = 2.2f;      // 이름 글자 크기
        private const string MODEL_HEAD = "Head";
        private const string MODEL_MUZZLE = "Muzzle";
        private const string MODEL_SPRITE = "Model";   // 병사 프리팹의 그림 자식 이름
        private const string MODEL_HAND = "Hand";      // 병사 프리팹의 공격 VFX가 나오는 자식 이름

        private static readonly EWagonPartKind[] KindOrder = { EWagonPartKind.Turret, EWagonPartKind.Barracks, EWagonPartKind.Armor, EWagonPartKind.Support, EWagonPartKind.Engine, EWagonPartKind.Rune, EWagonPartKind.Cargo, EWagonPartKind.Plank };

        [SerializeField] private TMP_FontAsset labelFont;
        [SerializeField] private GameObject unitPrefab;   // 전투 병사 프리팹, 날개가 달린 그림(Model)만 복사한다

        private readonly ResourceTable resources = new ResourceTable(new ResourceLoader());
        private bool loaded;

        #region 준비와 정리

        /// <summary>기물을 불러와 늘어놓기 시작한다.</summary>
        private void Start()
        {
            LoadAsync().Forget();
        }

        /// <summary>불러온 기물을 내린다.</summary>
        private void OnDestroy()
        {
            if (loaded) resources.Unload(Defines.Resource.Label.PIECE_BOOK);
        }

        /// <summary>도감 라벨로 기물을 모두 불러와 늘어놓는다.</summary>
        /// <returns>작업</returns>
        private async UniTaskVoid LoadAsync()
        {
            await StatusFactory.LoadAsync();
            await resources.LoadAsync(Defines.Resource.Label.PIECE_BOOK);
            loaded = true;
            if (this == null) return;
            Layout(resources.GetAll<WagonPartData>());
        }

        #endregion

        #region 늘어놓기

        /// <summary>상점 기물과 타워를 종족마다 한 줄, 줄 안은 타워 → 종류 → 등급 순으로 놓는다.</summary>
        /// <param name="pieces">불러온 기물</param>
        private void Layout(List<WagonPartData> pieces)
        {
            pieces.RemoveAll(piece => piece.IsShopExcluded && !piece.IsTower);
            pieces.Sort(Compare);
            int row = -1;
            EFaction? faction = null;
            float x = 0f;
            foreach (WagonPartData piece in pieces)
            {
                if (piece.Faction != faction)
                {
                    faction = piece.Faction;
                    row++;
                    x = 0f;
                    Label(transform, new Vector3(-3f, 0f, row * ROW_GAP), EquipmentText.FactionName(piece.Faction), LABEL_SIZE * 2f);
                }
                Vector2Int size = piece.GetSize(0);
                float width = size.x * WagonGrid.CELL_SIZE;
                float slot = Mathf.Max(SLOT_MIN, width + (piece is BarracksPieceData ? UNIT_GAP * 2f : 0f));
                PlacePiece(piece, new Vector3(x + slot * 0.5f, 0f, row * ROW_GAP), width);
                x += slot + SLOT_GAP + (piece is BarracksPieceData barracks ? GetUnitDistance(barracks) : 0f);   // 병사 옆 과녁 자리까지 비운다
            }
        }

        /// <summary>종족 → 타워 먼저 → 종류 → 등급 → 이름 순으로 견준다.</summary>
        /// <param name="a">기물</param>
        /// <param name="b">기물</param>
        /// <returns>순서</returns>
        private static int Compare(WagonPartData a, WagonPartData b)
        {
            int order = a.Faction.CompareTo(b.Faction);
            if (order == 0) order = b.IsTower.CompareTo(a.IsTower);
            if (order == 0) order = Array.IndexOf(KindOrder, a.Kind).CompareTo(Array.IndexOf(KindOrder, b.Kind));
            if (order == 0) order = a.Grade.CompareTo(b.Grade);
            return order != 0 ? order : string.CompareOrdinal(a.Id, b.Id);
        }

        /// <summary>기물 모형과 이름을 놓고, 막사면 병사를, 포탑이면 과녁과 쏘는 연출을 붙인다.</summary>
        /// <param name="piece">기물</param>
        /// <param name="position">기물 가운데 자리</param>
        /// <param name="width">기물 좌우 폭 (m)</param>
        private void PlacePiece(WagonPartData piece, Vector3 position, float width)
        {
            Transform root = new GameObject(piece.Id).transform;
            root.SetParent(transform, false);
            root.localPosition = position;
            Transform model = piece.Model != null ? Instantiate(piece.Model, root).transform : Placeholder(root, piece, width);
            string name = piece.Model != null ? piece.DisplayName : $"{piece.DisplayName}\n<size=70%>(모형 없음)</size>";
            Label(root, new Vector3(0f, 0f, -piece.GetSize(0).y * WagonGrid.CELL_SIZE * 0.5f - 0.6f), name, LABEL_SIZE);
            if (piece is BarracksPieceData barracks) PlaceUnit(root, barracks, width);
            if (piece is TurretPieceData turret) PlaceTurret(root, turret, model);
        }

        /// <summary>모형이 없는 기물 자리에 기물 색 상자를 놓는다.</summary>
        /// <param name="root">기물 루트</param>
        /// <param name="piece">기물</param>
        /// <param name="width">좌우 폭 (m)</param>
        /// <returns>상자</returns>
        private static Transform Placeholder(Transform root, WagonPartData piece, float width)
        {
            Transform box = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            box.SetParent(root, false);
            box.localScale = new Vector3(width * 0.9f, 0.6f, piece.GetSize(0).y * WagonGrid.CELL_SIZE * 0.9f);
            box.localPosition = Vector3.up * 0.3f;
            box.GetComponent<Renderer>().material.color = piece.Color;
            return box;
        }

        /// <summary>바닥에 눕혀 카메라 쪽으로 기운 이름 글자를 놓는다.</summary>
        /// <param name="parent">부모</param>
        /// <param name="position">부모 기준 자리</param>
        /// <param name="text">글</param>
        /// <param name="size">글자 크기</param>
        private void Label(Transform parent, Vector3 position, string text, float size)
        {
            TextMeshPro label = new GameObject("Label").AddComponent<TextMeshPro>();
            label.transform.SetParent(parent, false);
            label.transform.localPosition = position + Vector3.up * 0.05f;
            label.transform.localRotation = Quaternion.Euler(50f, 0f, 0f);
            label.rectTransform.sizeDelta = new Vector2(SLOT_MIN + SLOT_GAP, 1.5f);
            if (labelFont != null) label.font = labelFont;
            label.fontSize = size;
            label.alignment = TextAlignmentOptions.Top;
            label.text = text;
        }

        #endregion

        #region 병사와 포탑 보여 주기

        /// <summary>막사 옆에 나오는 병사 하나를 전투 병사 그림으로 세우고 오른쪽 과녁을 공격하게 한다, 공중군은 하늘에 띄우고 날개를 단다.</summary>
        /// <param name="root">막사 루트</param>
        /// <param name="barracks">막사 기물</param>
        /// <param name="width">막사 좌우 폭 (m)</param>
        private void PlaceUnit(Transform root, BarracksPieceData barracks, float width)
        {
            if (unitPrefab == null) return;
            bool airborne = barracks.UnitMove != EUnitMove.Ground;
            Transform unit = new GameObject("Unit").transform;
            unit.SetParent(root, false);
            unit.localPosition = new Vector3(width * 0.5f + UNIT_GAP, airborne ? AIR_HEIGHT : 0f, 0f);
            unit.localScale = unitPrefab.transform.localScale * barracks.UnitScale;
            Transform model = Instantiate(unitPrefab.transform.Find(MODEL_SPRITE), unit, false);
            Animator animator = model.GetComponent<Animator>();
            animator.runtimeAnimatorController = barracks.UnitAnimator;
            model.GetComponent<SpriteRenderer>().sprite = barracks.UnitIcon;
            UnitWings wings = model.GetComponentInChildren<UnitWings>(true);
            wings.SetFaction(barracks.Faction);
            wings.gameObject.SetActive(barracks.UnitMove == EUnitMove.Flying);
            SkillVfxData vfx = barracks.UnitAttack != null ? barracks.UnitAttack.Vfx : null;
            if (vfx == null || vfx.Prefab == null) return;
            Transform hand = new GameObject(MODEL_HAND).transform;
            hand.SetParent(unit, false);
            hand.localPosition = Quaternion.Euler(0f, 90f, 0f) * unitPrefab.transform.Find(MODEL_HAND).localPosition;   // 전투 병사는 앞(Z)을, 여기서는 오른쪽을 본다
            Transform target = CreateTarget(root, new Vector3(unit.localPosition.x + GetUnitDistance(barracks), 0.25f, 0f), new Vector3(0.2f, 0.25f, 0.2f));
            ShowcaseShooter shooter = unit.gameObject.AddComponent<ShowcaseShooter>();
            shooter.Init(hand, target);
            float speed = (float)barracks.UnitStats.GetBaseValue(EStatType.AttackSpeed);
            unit.gameObject.AddComponent<ShowcaseUnit>().Init(vfx, shooter, animator, speed, airborne && !IsRanged(barracks));
        }

        /// <summary>병사가 과녁에서 떨어져 설 거리를 구한다.</summary>
        /// <param name="barracks">막사 기물</param>
        /// <returns>거리 (m)</returns>
        private static float GetUnitDistance(BarracksPieceData barracks)
        {
            return IsRanged(barracks) ? TARGET_DISTANCE : MELEE_DISTANCE;
        }

        /// <summary>병사의 공격 VFX가 날아가는지 확인한다.</summary>
        /// <param name="barracks">막사 기물</param>
        /// <returns>원거리 공격인지</returns>
        private static bool IsRanged(BarracksPieceData barracks)
        {
            return barracks.UnitAttack != null && barracks.UnitAttack.Vfx != null && barracks.UnitAttack.Vfx.MotionType != ESkillMotionType.Impact;
        }

        /// <summary>과녁 원기둥을 세운다.</summary>
        /// <param name="root">기물 루트</param>
        /// <param name="position">루트 기준 가운데 자리</param>
        /// <param name="scale">크기</param>
        /// <returns>과녁</returns>
        private static Transform CreateTarget(Transform root, Vector3 position, Vector3 scale)
        {
            Transform target = GameObject.CreatePrimitive(PrimitiveType.Cylinder).transform;
            target.name = "Target";
            target.SetParent(root, false);
            target.localPosition = position;
            target.localScale = scale;
            return target;
        }

        /// <summary>포탑 뒤에 과녁을 세우고 모형의 머리·포구로 쏘는 연출을 붙인다.</summary>
        /// <param name="root">포탑 루트</param>
        /// <param name="turret">포탑 기물</param>
        /// <param name="model">놓은 모형</param>
        private static void PlaceTurret(Transform root, TurretPieceData turret, Transform model)
        {
            Transform target = CreateTarget(root, new Vector3(0f, 0.4f, TARGET_DISTANCE), new Vector3(0.35f, 0.4f, 0.35f));
            Transform head = model.Find(MODEL_HEAD);
            Transform muzzle = head != null ? head.Find(MODEL_MUZZLE) : null;
            float speed = (float)turret.TurretStats.GetBaseValue(EStatType.AttackSpeed);
            ShowcaseShooter shooter = root.gameObject.AddComponent<ShowcaseShooter>();
            shooter.Init(muzzle != null ? muzzle : model, target);
            root.gameObject.AddComponent<ShowcaseTurret>().Init(turret.Attack, head, shooter, target, speed);
        }

        #endregion
    }
}
