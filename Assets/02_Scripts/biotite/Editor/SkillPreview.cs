using System;
using Skills;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SkillEditor
{
    // 시전자와 적을 세워 두고 SkillVfxData의 궤적대로 VFX가 나가는 모습을 그린다
    public class SkillPreview : IDisposable
    {
        private const float FALLBACK_SCALE = 0.3f;   // 프리팹이 없을 때 쓰는 구체 크기
        private const float IMPACT_FRONT = 0.9f;     // 도착 VFX를 적 큐브에 가리지 않게 카메라 쪽으로 당기는 거리

        private readonly PreviewRenderUtility utility;
        private readonly GameObject caster;
        private readonly GameObject target;
        private readonly GameObject fallback;        // 프리팹 대신 보여줄 구체
        private GameObject sourcePrefab;             // 지금 인스턴스를 만든 프리팹
        private GameObject instance;
        private ParticleSystem[] particles = Array.Empty<ParticleSystem>();
        private GameObject sourceImpact;             // 지금 도착 VFX 인스턴스를 만든 프리팹
        private GameObject impactInstance;
        private ParticleSystem[] impactParticles = Array.Empty<ParticleSystem>();

        public float TargetDistance { get; set; } = 8f;   // 시전자와 적 사이 거리

        private Vector3 SelfPoint => new Vector3(0f, 1.5f, 0f);              // 시전자 손 높이
        private Vector3 TargetPoint => new Vector3(0f, 0.5f, TargetDistance); // 적 중심

        /// <summary>시전자(캡슐), 적(큐브), 조명을 가진 미리보기 장면을 만든다.</summary>
        public SkillPreview()
        {
            utility = new PreviewRenderUtility();
            utility.camera.fieldOfView = 50f;
            utility.camera.nearClipPlane = 0.05f;
            utility.camera.farClipPlane = 200f;
            utility.camera.clearFlags = CameraClearFlags.SolidColor;
            utility.camera.backgroundColor = new Color(0.22f, 0.22f, 0.25f);
            utility.lights[0].intensity = 1.2f;
            utility.lights[0].transform.rotation = Quaternion.Euler(40f, -30f, 0f);
            utility.lights[1].intensity = 0.6f;
            utility.ambientColor = new Color(0.35f, 0.35f, 0.35f);
            caster = CreatePrimitive(PrimitiveType.Capsule, new Color(0.3f, 0.5f, 0.9f));
            target = CreatePrimitive(PrimitiveType.Cube, new Color(0.9f, 0.35f, 0.3f));
            fallback = CreatePrimitive(PrimitiveType.Sphere, new Color(1f, 0.85f, 0.3f));
            fallback.transform.localScale = Vector3.one * FALLBACK_SCALE;
        }

        /// <summary>미리보기 장면과 만든 오브젝트를 정리한다.</summary>
        public void Dispose()
        {
            DestroyInstance();
            DestroyImpact();
            utility.Cleanup();
        }

        /// <summary>time 시점의 VFX 위치를 계산하고, 도착한 뒤에는 도착 VFX를 적 자리에 그려 rect에 그린다.</summary>
        /// <param name="rect">그릴 영역</param>
        /// <param name="vfx">그릴 VFX 데이터, 없으면 시전자와 적만 그린다</param>
        /// <param name="time">재생 시작 후 경과 시간 (초)</param>
        public void Draw(Rect rect, SkillVfxData vfx, float time)
        {
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }
            LayoutScene();
            SyncInstance(vfx != null ? vfx.Prefab : null, vfx != null ? vfx.Scale : 1f);
            SyncImpact(vfx != null ? vfx.ImpactPrefab : null, vfx != null ? vfx.ImpactScale : 1f);
            GameObject shown = instance != null ? instance : fallback;
            bool visible = vfx != null && time <= vfx.Duration;
            shown.SetActive(visible);
            if (visible)
            {
                PlaceVfx(shown, vfx, time);
            }
            if (impactInstance != null)
            {
                PlaceImpact(vfx, time);
            }
            utility.BeginPreview(rect, GUIStyle.none);
            utility.camera.Render();
            Texture texture = utility.EndPreview();
            GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill, false);
        }

        /// <summary>거리에 맞춰 시전자, 적, 카메라를 배치한다.</summary>
        private void LayoutScene()
        {
            caster.transform.position = new Vector3(0f, 1f, 0f);
            target.transform.position = TargetPoint;
            Vector3 center = new Vector3(0f, 1f, TargetDistance * 0.5f);
            Vector3 cameraPosition = center + new Vector3(-TargetDistance * 0.9f, TargetDistance * 0.45f, -TargetDistance * 0.15f);
            utility.camera.transform.SetPositionAndRotation(cameraPosition, Quaternion.LookRotation(center - cameraPosition));
        }

        /// <summary>VFX를 궤적 위치에 두고 진행 방향을 보게 하며 파티클을 그 시간까지 돌린다.</summary>
        /// <param name="shown">움직일 오브젝트</param>
        /// <param name="vfx">움직임 데이터</param>
        /// <param name="time">경과 시간 (초)</param>
        private void PlaceVfx(GameObject shown, SkillVfxData vfx, float time)
        {
            float t = time / vfx.Duration;
            Vector3 position = SkillMotion.Evaluate(vfx, SelfPoint, TargetPoint, t);
            Vector3 ahead = SkillMotion.Evaluate(vfx, SelfPoint, TargetPoint, t + 0.01f);
            Vector3 direction = ahead - position;
            Quaternion rotation = direction.sqrMagnitude > 0.000001f ? Quaternion.LookRotation(direction) : Quaternion.LookRotation(TargetPoint - SelfPoint);
            shown.transform.SetPositionAndRotation(position, rotation);
            foreach (ParticleSystem particle in particles)
            {
                particle.Simulate(time, false, true);
            }
        }

        /// <summary>도착 VFX를 날아간 뒤 도착 VFX 유지 시간 동안만 적 자리에 두고 파티클을 그 시간까지 돌린다.</summary>
        /// <param name="vfx">도착 VFX 데이터</param>
        /// <param name="time">경과 시간 (초)</param>
        private void PlaceImpact(SkillVfxData vfx, float time)
        {
            float elapsed = time - vfx.Duration;
            bool visible = elapsed >= 0f && elapsed <= vfx.ImpactLifetime;
            impactInstance.SetActive(visible);
            if (!visible)
            {
                return;
            }
            Vector3 toCamera = (utility.camera.transform.position - TargetPoint).normalized;
            impactInstance.transform.position = TargetPoint + toCamera * IMPACT_FRONT;
            foreach (ParticleSystem particle in impactParticles)
            {
                particle.Simulate(elapsed, false, true);
            }
        }

        /// <summary>프리팹이나 크기가 바뀌었으면 기존 인스턴스를 지우고 새로 만든다.</summary>
        /// <param name="prefab">그릴 프리팹</param>
        /// <param name="scale">크기 배율</param>
        private void SyncInstance(GameObject prefab, float scale)
        {
            if (prefab == sourcePrefab && (prefab == null || (instance != null && Mathf.Approximately(instance.transform.localScale.x, prefab.transform.localScale.x * scale))))
            {
                return;
            }
            DestroyInstance();
            sourcePrefab = prefab;
            if (prefab != null)
            {
                instance = CreateScaled(prefab, scale);
                particles = instance.GetComponentsInChildren<ParticleSystem>(true);
            }
            fallback.SetActive(false);
        }

        /// <summary>도착 VFX 프리팹이나 크기가 바뀌었으면 기존 인스턴스를 지우고 새로 만든다.</summary>
        /// <param name="prefab">도착 VFX 프리팹, 없으면 지우기만 한다</param>
        /// <param name="scale">크기 배율</param>
        private void SyncImpact(GameObject prefab, float scale)
        {
            if (prefab == sourceImpact && (prefab == null || (impactInstance != null && Mathf.Approximately(impactInstance.transform.localScale.x, prefab.transform.localScale.x * scale))))
            {
                return;
            }
            DestroyImpact();
            sourceImpact = prefab;
            if (prefab != null)
            {
                impactInstance = CreateScaled(prefab, scale);
                impactParticles = impactInstance.GetComponentsInChildren<ParticleSystem>(true);
            }
        }

        /// <summary>SkillCaster처럼 VFX를 만들고 크기 배율을 건다 (파티클이 모두 부모 크기를 따르게 바꾼다).</summary>
        /// <param name="prefab">VFX 프리팹</param>
        /// <param name="scale">크기 배율</param>
        /// <returns>만든 인스턴스</returns>
        private GameObject CreateScaled(GameObject prefab, float scale)
        {
            GameObject created = utility.InstantiatePrefabInScene(prefab);
            created.transform.localScale *= scale;
            foreach (ParticleSystem particle in created.GetComponentsInChildren<ParticleSystem>(true))
            {
                ParticleSystem.MainModule main = particle.main;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            }
            return created;
        }

        /// <summary>미리보기 인스턴스를 지운다.</summary>
        private void DestroyInstance()
        {
            if (instance != null)
            {
                Object.DestroyImmediate(instance);
            }
            instance = null;
            sourcePrefab = null;
            particles = Array.Empty<ParticleSystem>();
        }

        /// <summary>도착 VFX 인스턴스를 지운다.</summary>
        private void DestroyImpact()
        {
            if (impactInstance != null)
            {
                Object.DestroyImmediate(impactInstance);
            }
            impactInstance = null;
            sourceImpact = null;
            impactParticles = Array.Empty<ParticleSystem>();
        }

        /// <summary>콜라이더를 뗀 단색 기본 도형을 미리보기 장면에 추가한다.</summary>
        /// <param name="type">도형 종류</param>
        /// <param name="color">도형 색</param>
        /// <returns>만든 오브젝트</returns>
        private GameObject CreatePrimitive(PrimitiveType type, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            Renderer renderer = go.GetComponent<Renderer>();
            Material material = new Material(renderer.sharedMaterial) { color = color, hideFlags = HideFlags.HideAndDontSave };
            renderer.sharedMaterial = material;
            utility.AddSingleGO(go);
            return go;
        }
    }
}
