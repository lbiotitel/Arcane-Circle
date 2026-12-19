using System.Collections.Generic;
using Enemies;
using UnityEngine;

namespace WagonSystem
{
    // 기물 머리 위에 걸린 상태이상과 보호막을 그림으로 나란히 띄운다, 바뀔 때만 다시 놓는다 (한 줄이 차면 위로 쌓는다)
    public class PartStatusIcons : MonoBehaviour
    {
        private const float ICON_SIZE = 0.22f;      // 그림 크기 (m)
        private const float SPACING = 0.24f;        // 그림 사이 간격 (m)
        private const float HEAD_GAP = 0.2f;        // 기물 꼭대기와 그림 사이 (m)
        private const int MIN_PER_ROW = 3;          // 한 칸 기물이 한 줄에 놓는 수
        private const int MAX_PER_ROW = 5;          // 큰 기물이 한 줄에 놓는 최대 수
        private const int SORTING_ORDER = 100;      // 다른 스프라이트보다 앞에 그리는 순서

        private RunnerPart part;
        private Sprite shieldIcon;
        private int perRow;

        private readonly List<StatusData> actives = new List<StatusData>();            // 지금 걸린 것, 순서대로
        private readonly List<Sprite> sprites = new List<Sprite>();                    // 지금 띄울 그림
        private readonly List<SpriteRenderer> renderers = new List<SpriteRenderer>();  // 모자라면 늘려 쓴다

        /// <summary>기물 꼭대기 위에 아이콘 자리를 만든다.</summary>
        /// <param name="part">상태를 보여 줄 기물</param>
        /// <param name="shieldIcon">보호막·무적일 때 띄울 그림</param>
        public static void Create(RunnerPart part, Sprite shieldIcon)
        {
            float top = part.transform.position.y;
            foreach (Renderer renderer in part.GetComponentsInChildren<Renderer>()) top = Mathf.Max(top, renderer.bounds.max.y);
            GameObject item = new GameObject("StatusIcons");
            item.transform.SetParent(part.transform, false);
            item.transform.position = new Vector3(part.Position.x, top + HEAD_GAP, part.Position.z);
            item.AddComponent<SpriteBillboard>();
            PartStatusIcons icons = item.AddComponent<PartStatusIcons>();
            icons.part = part;
            icons.shieldIcon = shieldIcon;
            icons.perRow = Mathf.Clamp(Mathf.FloorToInt(part.HalfWidth * 2f / SPACING), MIN_PER_ROW, MAX_PER_ROW);
        }

        /// <summary>바뀌는 것을 구독하고 이미 걸려 있던 것을 그린다.</summary>
        private void Start()
        {
            part.Status.OnAdded += HandleStatusChanged;
            part.Status.OnRemoved += HandleStatusChanged;
            part.OnShieldChanged += HandleGuardChanged;
            part.OnInvincibleChanged += HandleGuardChanged;
            Redraw();
        }

        /// <summary>조립 모델에 남는 상태이상 모음과 기물의 구독을 푼다.</summary>
        private void OnDestroy()
        {
            part.Status.OnAdded -= HandleStatusChanged;
            part.Status.OnRemoved -= HandleStatusChanged;
            part.OnShieldChanged -= HandleGuardChanged;
            part.OnInvincibleChanged -= HandleGuardChanged;
        }

        /// <summary>상태이상이 걸리거나 풀리면 다시 그린다.</summary>
        /// <param name="data">바뀐 상태이상</param>
        private void HandleStatusChanged(StatusData data)
        {
            Redraw();
        }

        /// <summary>보호막이나 무적이 바뀌면 방패가 나타나거나 사라질 때만 다시 그린다.</summary>
        /// <param name="changed">바뀐 기물</param>
        private void HandleGuardChanged(RunnerPart changed)
        {
            if (IsGuarded() != (sprites.Count > 0 && sprites[0] == shieldIcon)) Redraw();
        }

        /// <summary>방패를 띄울지 확인한다.</summary>
        /// <returns>부서지지 않았고 보호막이나 무적이 있는지</returns>
        private bool IsGuarded()
        {
            return !part.Part.IsBroken && (part.Shield > 0d || part.IsInvincible);
        }

        /// <summary>방패를 맨 앞에, 걸린 상태이상을 순서대로 가운데 맞춰 놓고 남는 그림은 끈다.</summary>
        private void Redraw()
        {
            sprites.Clear();
            if (IsGuarded()) sprites.Add(shieldIcon);
            part.Status.CollectActive(actives);
            foreach (StatusData data in actives) if (data.Icon != null) sprites.Add(data.Icon);
            while (renderers.Count < sprites.Count) renderers.Add(AddRenderer());
            for (int i = 0; i < renderers.Count; i++)
            {
                bool shown = i < sprites.Count;
                renderers[i].enabled = shown;
                if (!shown) continue;
                int row = i / perRow;
                int inRow = Mathf.Min(perRow, sprites.Count - row * perRow);
                renderers[i].sprite = sprites[i];
                renderers[i].transform.localPosition = new Vector3((i % perRow - (inRow - 1) * 0.5f) * SPACING, row * SPACING, 0f);
                renderers[i].transform.localScale = Vector3.one * (ICON_SIZE / sprites[i].bounds.size.x);
            }
        }

        /// <summary>그림 하나를 그릴 렌더러를 만든다.</summary>
        /// <returns>새 렌더러</returns>
        private SpriteRenderer AddRenderer()
        {
            GameObject item = new GameObject("Icon");
            item.transform.SetParent(transform, false);
            SpriteRenderer icon = item.AddComponent<SpriteRenderer>();
            icon.sortingOrder = SORTING_ORDER;
            return icon;
        }
    }
}
