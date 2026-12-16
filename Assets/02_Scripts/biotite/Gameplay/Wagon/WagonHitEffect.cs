using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace WagonSystem
{
    // 마차가 맞으면 맞은 기물이나 요새만 톡 튀기고 하얗게 밝혔다가 원래 색(깎인 기물은 그을린 색)으로 돌린다
    public class WagonHitEffect
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private const float FLASH_BRIGHTNESS = 4f;    // 맞은 순간 원래 색에 곱하는 밝기
        private const float FLASH_DURATION = 0.12f;   // 원래 색으로 돌아오는 시간 (초)
        private const float PUNCH_SCALE = 0.06f;      // 요새가 튀는 크기 비율
        private const float PART_PUNCH = 0.14f;       // 기물이 튀는 크기 비율
        private const float PUNCH_DURATION = 0.15f;   // 튀었다 돌아오는 시간 (초)

        private readonly Transform body;
        private readonly Dictionary<Transform, List<(Renderer renderer, Color color)>> groups = new Dictionary<Transform, List<(Renderer renderer, Color color)>>();   // 기물 루트마다 렌더러와 원래 색, 요새는 차체가 열쇠
        private readonly Dictionary<Transform, Tween> flashes = new Dictionary<Transform, Tween>();   // 묶음마다 도는 번쩍임
        private readonly Dictionary<Transform, float> scorches = new Dictionary<Transform, float>();   // 기물 루트마다 칠한 밝기
        private readonly Dictionary<Renderer, float> shades = new Dictionary<Renderer, float>();       // 렌더러마다 그을린 밝기 (없으면 1)
        private readonly Dictionary<Transform, Color> rootTints = new Dictionary<Transform, Color>();   // 기물 루트마다 입힌 상태이상 색
        private readonly Dictionary<Renderer, Color> tints = new Dictionary<Renderer, Color>();         // 렌더러마다 입힌 색 (없으면 흰색)
        private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        private Tween punch;

        /// <summary>튀길 차체를 받는다.</summary>
        /// <param name="body">마차 차체</param>
        public WagonHitEffect(Transform body)
        {
            this.body = body;
        }

        /// <summary>모형을 새로 만들면 번쩍일 렌더러와 원래 색을 기물과 요새로 나눠 다시 모은다.</summary>
        /// <param name="model">만든 모형의 부모</param>
        /// <param name="pieces">판자를 뺀 기물</param>
        public void Track(Transform model, IReadOnlyList<RunnerPart> pieces)
        {
            foreach (Tween flash in flashes.Values) flash.Kill();
            flashes.Clear();
            groups.Clear();
            groups[body] = new List<(Renderer renderer, Color color)>();
            foreach (RunnerPart piece in pieces) groups[piece.transform] = new List<(Renderer renderer, Color color)>();
            scorches.Clear();
            shades.Clear();
            rootTints.Clear();
            tints.Clear();
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.sharedMaterial == null || !renderer.sharedMaterial.HasProperty(BaseColorId)) continue;
                renderer.GetPropertyBlock(block);
                RunnerPart owner = renderer.GetComponentInParent<RunnerPart>(true);
                groups[owner != null ? owner.transform : body].Add((renderer, block.HasColor(BaseColorId) ? block.GetColor(BaseColorId) : renderer.sharedMaterial.GetColor(BaseColorId)));
            }
        }

        /// <summary>기물 모형의 그을린 밝기를 정하고 바뀌었으면 다시 칠한다.</summary>
        /// <param name="root">기물 루트</param>
        /// <param name="brightness">남은 밝기 (1이면 멀쩡함)</param>
        public void SetScorch(Transform root, float brightness)
        {
            if (scorches.TryGetValue(root, out float before) && Mathf.Approximately(before, brightness)) return;
            scorches[root] = brightness;
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true)) shades[renderer] = brightness;
            Repaint(root);
        }

        /// <summary>기물 하나에 상태이상 색을 입힌다, 색이 바뀔 때만 다시 칠한다.</summary>
        /// <param name="root">기물 루트</param>
        /// <param name="color">입힐 색, 흰색이면 원래대로</param>
        public void SetTint(Transform root, Color color)
        {
            Color before = rootTints.TryGetValue(root, out Color found) ? found : Color.white;
            if (before == color) return;
            rootTints[root] = color;
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true)) tints[renderer] = color;
            Repaint(root);
        }

        /// <summary>모든 번쩍임을 멈추고 지금 색으로 바로 칠한다.</summary>
        public void Repaint()
        {
            foreach (Transform root in groups.Keys) Repaint(root);
        }

        /// <summary>한 묶음의 번쩍임을 멈추고 지금 색으로 바로 칠한다.</summary>
        /// <param name="root">기물 루트나 차체</param>
        private void Repaint(Transform root)
        {
            if (flashes.TryGetValue(root, out Tween flash)) flash.Kill();
            SetBrightness(root, 1f);
        }

        /// <summary>요새를 튀기고 기물을 뺀 바닥·몸통·다리만 번쩍인다.</summary>
        public void PlayBody()
        {
            punch?.Kill(true);
            punch = body.DOPunchScale(Vector3.one * PUNCH_SCALE, PUNCH_DURATION, 6, 0.6f).SetLink(body.gameObject);
            Flash(body);
        }

        /// <summary>맞은 기물만 번쩍이고, 튀길 때 다른 연출이 돌고 있으면 그대로 둔다.</summary>
        /// <param name="root">기물 루트</param>
        /// <param name="punched">튀길지</param>
        public void PlayPart(Transform root, bool punched)
        {
            if (punched && !DOTween.IsTweening(root)) root.DOPunchScale(Vector3.one * PART_PUNCH, PUNCH_DURATION, 6, 0.6f).SetLink(root.gameObject);
            Flash(root);
        }

        /// <summary>한 묶음을 밝혔다가 원래 색으로 돌린다.</summary>
        /// <param name="root">기물 루트나 차체</param>
        private void Flash(Transform root)
        {
            if (flashes.TryGetValue(root, out Tween before)) before.Kill();
            flashes[root] = DOVirtual.Float(FLASH_BRIGHTNESS, 1f, FLASH_DURATION, value => SetBrightness(root, value)).SetLink(root.gameObject);
        }

        /// <summary>한 묶음의 색을 원래 색의 몇 배로 맞춘다.</summary>
        /// <param name="root">기물 루트나 차체</param>
        /// <param name="brightness">밝기 배율 (1이면 원래 색)</param>
        private void SetBrightness(Transform root, float brightness)
        {
            foreach ((Renderer renderer, Color color) in groups[root])
            {
                if (renderer == null) continue;
                float light = shades.TryGetValue(renderer, out float shade) ? brightness * shade : brightness;
                Color tint = tints.TryGetValue(renderer, out Color found) ? found : Color.white;
                renderer.GetPropertyBlock(block);
                block.SetColor(BaseColorId, new Color(color.r * light * tint.r, color.g * light * tint.g, color.b * light * tint.b, color.a));
                renderer.SetPropertyBlock(block);
            }
        }
    }
}
