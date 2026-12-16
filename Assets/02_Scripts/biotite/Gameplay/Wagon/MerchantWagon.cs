using System.Collections.Generic;
using DG.Tweening;
using RunSystem;
using UISystem;
using UnityEngine;

namespace WagonSystem
{
    // 상인의 거북 요새, 준비 화면에서 등에 파는 기물 모형을 진열한다 (RunShopUI가 직접 부른다)
    public class MerchantWagon : MonoBehaviour
    {
        private const float SMALL_SCALE = 0.85f;   // 가로세로 2칸 이하 진열 기물의 크기 비율
        private const float LARGE_SCALE = 0.65f;   // 더 큰 기물의 크기 비율, 옆 기물과 겹치지 않게 줄인다
        private const int SMALL_CELLS = 2;

        private const float MAT_HEIGHT = 0.04f;    // 깔개 두께 (m)
        private const float MAT_MARGIN = 0.12f;    // 깔개가 기물 밖으로 나오는 폭 (m)
        private const float MAT_RIM = 0.05f;       // 등급 색 테두리 폭 (m)
        private static readonly Color matColor = new Color(0.93f, 0.87f, 0.72f);

        private const float PLATE_HEIGHT = 0.06f;    // 모형이 없는 판자를 대신하는 받침 두께 (m)
        private const int COLUMNS = 2;

        [SerializeField] private RunnerTreadmill treadmill;   // 걷는 만큼 다리를 움직일 배경
        private FortressDrive drive;

        [SerializeField] private FortressData fortress;     // 거북 겉모습, 바닥 모형이 등딱지 전체다
        [SerializeField] private GameObject cargoModel;     // 등 뒤쪽 양옆에 쌓은 짐
        [SerializeField] private Vector2Int deckSize = new Vector2Int(5, 8);   // 다리·머리·꼬리를 붙일 몸통 가로·세로 칸 수

        [SerializeField] private Vector3 chestPoint = new Vector3(-1.4f, 1.55f, -2.75f);   // 궤짝 앞, 판매 팻말 자리 (로컬 m)
        [SerializeField] private Vector3 bellPoint = new Vector3(0f, 0.4f, -4.1f);         // 꼬리 방울 아래, 다시 뽑기 팻말 자리 (로컬 m)
        private const float BELL_SWING = 30f;       // 방울이 흔들리는 각도 (도)
        private const float BELL_DURATION = 0.5f;   // 방울이 흔들리는 시간 (초)
        private Transform tail;

        private static readonly Vector3 chestInside = new Vector3(0f, 0.2f, 0.65f);   // 판매 팻말에서 궤짝 속까지 (로컬 m)
        private const float TAKE_DURATION = 0.3f;   // 판 기물이 궤짝으로 들어가는 시간 (초)
        private const float CARGO_PUNCH = 0.08f;    // 짐이 출렁이는 비율
        private Transform cargo;

        public Vector3 ChestPosition => transform.TransformPoint(chestPoint);
        public Vector3 BellPosition => transform.TransformPoint(bellPoint);

        [SerializeField] private Vector2 slotGap = new Vector2(1.7f, 1.9f);   // 진열 자리 사이 가로·세로 거리 (m)
        [SerializeField] private Material plateMaterial;
        private MaterialPropertyBlock block;

        private readonly List<Transform> slots = new List<Transform>();
        private readonly List<WagonPartData> shown = new List<WagonPartData>();   // 자리마다 지금 세운 기물, 빈 자리는 null

        /// <summary>거북을 한 번 만든다.</summary>
        private void Awake()
        {
            block = new MaterialPropertyBlock();
            BuildFortress();
        }

        /// <summary>배경이 흐르는 만큼 걷기 시작한다.</summary>
        private void OnEnable()
        {
            treadmill.OnScrolled += Walk;
        }

        /// <summary>걷기를 멈춘다.</summary>
        private void OnDisable()
        {
            treadmill.OnScrolled -= Walk;
        }

        /// <summary>간 만큼 다리를 움직인다.</summary>
        /// <param name="step">이번에 간 거리 (m)</param>
        private void Walk(float step)
        {
            drive.Advance(step);
        }

        /// <summary>요새를 보이고 바뀐 자리의 기물만 다시 세운다.</summary>
        /// <param name="offers">진열 기물, 팔린 자리는 null</param>
        public void Show(IReadOnlyList<WagonPartData> offers)
        {
            gameObject.SetActive(true);
            while (slots.Count < offers.Count) AddSlot(offers.Count);
            for (int i = 0; i < offers.Count; i++)
            {
                if (shown[i] == offers[i]) continue;
                shown[i] = offers[i];
                foreach (Transform child in slots[i]) Destroy(child.gameObject);
                if (offers[i] != null) BuildPiece(slots[i], offers[i]);
            }
        }

        /// <summary>요새를 치운다.</summary>
        public void Hide()
        {
            gameObject.SetActive(false);
        }

        /// <summary>끌고 있는 진열 기물을 자리에서 숨긴다.</summary>
        /// <param name="index">진열 칸 번호, 음수면 모두 보인다</param>
        public void SetHeld(int index)
        {
            for (int i = 0; i < slots.Count; i++) slots[i].gameObject.SetActive(i != index);
        }

        /// <summary>판 기물의 모형을 작아지며 궤짝 속으로 들어가게 하고 치운다.</summary>
        /// <param name="model">판 기물의 모형</param>
        public void TakeIn(Transform model)
        {
            model.SetParent(transform, true);
            model.DOLocalJump(chestPoint + chestInside, 1f, 1, TAKE_DURATION).SetLink(model.gameObject);
            model.DOScale(0f, TAKE_DURATION).SetEase(Ease.InQuad).SetLink(model.gameObject);
            Destroy(model.gameObject, TAKE_DURATION);
            cargo.DOComplete();
            cargo.DOPunchScale(Vector3.one * CARGO_PUNCH, TAKE_DURATION).SetDelay(TAKE_DURATION * 0.7f).SetLink(cargo.gameObject);
        }

        /// <summary>꼬리의 방울을 흔든다.</summary>
        public void RingBell()
        {
            tail.DOComplete();
            tail.DOPunchRotation(Vector3.up * BELL_SWING, BELL_DURATION).SetLink(tail.gameObject);
        }

        /// <summary>진열 자리 가운데를 구한다.</summary>
        /// <param name="index">진열 칸 번호</param>
        /// <returns>바닥 윗면의 월드 좌표</returns>
        public Vector3 SlotPosition(int index)
        {
            return slots[index].position;
        }

        /// <summary>그 자리에 세운 기물 한 칸의 크기를 구한다.</summary>
        /// <param name="index">진열 칸 번호</param>
        /// <returns>한 칸의 크기 (m)</returns>
        public float CellSizeOf(int index)
        {
            return RunnerWagon.CELL_SIZE * slots[index].localScale.x;
        }

        /// <summary>등딱지를 놓고 아래에 배, 앞뒤에 머리와 꼬리, 위에 짐, 양옆에 다리를 단다.</summary>
        private void BuildFortress()
        {
            float deckBottom = fortress.DeckTop - FortressData.HeightOf(fortress.DeckModel);
            float hullBottom = deckBottom - FortressData.HeightOf(fortress.HullModel);
            Vector2 half = (Vector2)deckSize * (RunnerWagon.CELL_SIZE * 0.5f);
            Spawn(fortress.DeckModel, Vector3.up * deckBottom);
            Spawn(fortress.HullModel, Vector3.up * hullBottom);
            Spawn(fortress.FrontModel, new Vector3(0f, hullBottom, half.y - FortressData.BoundsOf(fortress.FrontModel).min.z));
            tail = Spawn(fortress.BackModel, new Vector3(0f, hullBottom, -half.y - FortressData.BoundsOf(fortress.BackModel).max.z));
            cargo = Spawn(cargoModel, Vector3.up * fortress.DeckTop);
            GameObject root = new GameObject("Drive");
            root.transform.SetParent(transform, false);
            drive = FortressDrive.Attach(root, fortress);
            drive.Init(fortress, transform, Rect.MinMaxRect(-half.x, -half.y, half.x, half.y), 0f);
        }

        /// <summary>모형 하나를 요새 아래에 놓는다.</summary>
        /// <param name="model">모형 프리팹</param>
        /// <param name="position">요새 로컬 위치</param>
        /// <returns>놓은 모형</returns>
        private Transform Spawn(GameObject model, Vector3 position)
        {
            Transform spawned = Instantiate(model, transform).transform;
            spawned.localPosition = position;
            return spawned;
        }

        /// <summary>앞줄부터 두 줄로 다음 진열 자리를 만든다 (마지막에 혼자면 가운데).</summary>
        /// <param name="total">진열 자리 수</param>
        private void AddSlot(int total)
        {
            int index = slots.Count;
            int rows = (total + COLUMNS - 1) / COLUMNS;
            bool alone = index == total - 1 && index % COLUMNS == 0;
            float x = alone ? 0f : (index % COLUMNS - (COLUMNS - 1) * 0.5f) * slotGap.x;
            float z = ((rows - 1) * 0.5f - index / COLUMNS) * slotGap.y;
            Transform slot = new GameObject($"Slot{index}").transform;
            slot.SetParent(transform, false);
            slot.localPosition = new Vector3(x, fortress.DeckTop, z);
            slots.Add(slot);
            shown.Add(null);
        }

        /// <summary>크기를 정하고 깔개 위에 기물 모형을 세운다 (모형이 없는 판자는 칸마다 받침을 깐다).</summary>
        /// <param name="slot">진열 자리</param>
        /// <param name="piece">기물</param>
        private void BuildPiece(Transform slot, WagonPartData piece)
        {
            Vector2Int size = piece.GetSize(0);
            slot.localScale = Vector3.one * (Mathf.Max(size.x, size.y) <= SMALL_CELLS ? SMALL_SCALE : LARGE_SCALE);
            BuildMat(slot, (Vector2)size * RunnerWagon.CELL_SIZE, GradeStyle.GetColor(piece.Grade));
            GameObject model = piece.GetModel(1);
            if (model != null)
            {
                Instantiate(model, slot).transform.localPosition += Vector3.up * MAT_HEIGHT;
                return;
            }
            Vector2 center = (Vector2)(size - Vector2Int.one) * 0.5f;
            foreach (Vector2Int cell in piece.GetCells(0))
            {
                Vector3 position = new Vector3((cell.x - center.x) * RunnerWagon.CELL_SIZE, MAT_HEIGHT + PLATE_HEIGHT * 0.5f, (center.y - cell.y) * RunnerWagon.CELL_SIZE);
                CreateBox(slot, position, new Vector3(RunnerWagon.CELL_SIZE, PLATE_HEIGHT, RunnerWagon.CELL_SIZE), piece.Color);
            }
        }

        /// <summary>기물보다 조금 넓은 밝은 깔개를 깔고 등급 색 테두리를 두른다.</summary>
        /// <param name="slot">진열 자리</param>
        /// <param name="size">기물을 감싸는 크기 (m)</param>
        /// <param name="rimColor">테두리 색</param>
        private void BuildMat(Transform slot, Vector2 size, Color rimColor)
        {
            Vector2 mat = size + Vector2.one * (MAT_MARGIN * 2f);
            Vector2 rim = mat + Vector2.one * (MAT_RIM * 2f);
            CreateBox(slot, Vector3.up * (MAT_HEIGHT * 0.25f), new Vector3(rim.x, MAT_HEIGHT * 0.5f, rim.y), rimColor);
            CreateBox(slot, Vector3.up * (MAT_HEIGHT * 0.5f), new Vector3(mat.x, MAT_HEIGHT, mat.y), matColor);
        }

        /// <summary>색을 입힌 상자 하나를 자리에 놓는다.</summary>
        /// <param name="slot">진열 자리</param>
        /// <param name="position">상자 가운데 (로컬 m)</param>
        /// <param name="scale">크기 (m)</param>
        /// <param name="color">색</param>
        private void CreateBox(Transform slot, Vector3 position, Vector3 scale, Color color)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(box.GetComponent<Collider>());
            box.transform.SetParent(slot, false);
            box.transform.localPosition = position;
            box.transform.localScale = scale;
            Renderer boxRenderer = box.GetComponent<Renderer>();
            boxRenderer.sharedMaterial = plateMaterial;
            block.SetColor("_BaseColor", color);
            boxRenderer.SetPropertyBlock(block);
        }
    }
}
