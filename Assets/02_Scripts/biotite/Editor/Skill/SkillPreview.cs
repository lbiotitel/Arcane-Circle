using System;
using System.Collections.Generic;
using Skills;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SkillEditor
{
    // 시전자와 적을 세워 두고 SkillVfxData의 궤적대로 VFX가 나가는 모습을 그린다 (연사·광역 원·능력 폭발 포함)
    public class SkillPreview : IDisposable
    {
        private const float FALLBACK_SCALE = 0.3f;   // 프리팹이 없을 때 쓰는 구체 크기
        private const float STEP = 1f / 60f;         // 파티클을 이어서 돌리는 한 칸 (초)
        private const int MAX_STEPS = 300;           // 한 번에 크게 건너뛸 때 나누는 최대 칸 수
        private const float SHOT_INTERVAL = 0.1f;    // 연사 간격 (초), Turret의 이어 쏘는 간격과 같다
        private const int MAX_SHOTS = 10;
        private const float BLAST_LIFETIME = 2f;     // 능력 폭발 VFX를 보여 줄 시간 (초), BlastEffect와 같다
        private const float LOOP_PAUSE = 0.5f;       // 반복 재생 사이 쉬는 시간 (초)
        private const int RING_SEGMENTS = 48;
        private const string MODEL_HEAD = "Head";       // 포탑 모형에서 도는 머리 자식 이름
        private const string MODEL_MUZZLE = "Muzzle";   // 머리 아래 포구 자식 이름

        // 연사 한 발의 탄과 도착 VFX
        private class Shot
        {
            public GameObject Instance { get; set; }
            public ParticleSystem[] Particles { get; set; }
            public GameObject Impact { get; set; }
            public ParticleSystem[] ImpactParticles { get; set; }
            public float StartTime { get; set; }
            public Vector3 AimOffset { get; set; }   // 여러 발이 겹쳐 보이지 않게 흔드는 조준점
        }

        private readonly PreviewRenderUtility utility;
        private readonly GameObject caster;
        private readonly GameObject target;
        private readonly Material fallbackMaterial;   // 프리팹 대신 보여줄 구체 색
        private readonly LineRenderer ring;           // 광역 공격 반경
        private readonly LineRenderer blastRing;      // 능력 폭발 반경
        private readonly List<Shot> shots = new List<Shot>();
        private readonly List<GameObject> targets = new List<GameObject>();   // 적 모형, 광역이면 원 안팎에 여럿
        private GameObject sourcePrefab;              // 지금 탄을 만든 프리팹
        private GameObject sourceImpact;              // 지금 도착 VFX를 만든 프리팹
        private float sourceScale;
        private float sourceImpactScale;
        private GameObject casterModel;               // 캡슐 대신 세운 시전자 모형
        private GameObject sourceCaster;              // 지금 시전자 모형을 만든 프리팹
        private Transform head;                       // 시전자 모형의 도는 머리
        private Transform muzzle;                     // 시전자 모형의 포구
        private GameObject targetPrefab;              // 적 모형 프리팹, 없으면 큐브
        private GameObject blastPrefab;
        private float blastScale = 1f;
        private float blastRadius;
        private GameObject blastInstance;
        private ParticleSystem[] blastParticles = Array.Empty<ParticleSystem>();
        private float lastTime;                       // 지난번에 그린 시간
        private bool needsRestart = true;             // 처음부터 다시 돌릴지

        public float TargetDistance { get; set; } = 8f;   // 시전자와 적 사이 거리

        private int shotCount = 1;
        public int ShotCount   // 한 번에 쏘는 발 수
        {
            get => shotCount;
            set => shotCount = Mathf.Clamp(value, 1, MAX_SHOTS);
        }

        #region 준비와 정리

        /// <summary>시전자(캡슐), 적(큐브), 반경 원, 조명을 가진 미리보기 장면을 만든다.</summary>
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
            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            fallbackMaterial = new Material(sphere.GetComponent<Renderer>().sharedMaterial) { color = new Color(1f, 0.85f, 0.3f), hideFlags = HideFlags.HideAndDontSave };
            Object.DestroyImmediate(sphere);
            ring = CreateRing(new Color(1f, 0.85f, 0.3f));
            blastRing = CreateRing(new Color(1f, 0.35f, 0.2f));
        }

        /// <summary>미리보기 장면과 만든 오브젝트를 정리한다.</summary>
        public void Dispose()
        {
            DestroyShots();
            DestroyTargets();
            SetBlast(null, 1f, 0f);
            SetActors(null, null);
            Object.DestroyImmediate(fallbackMaterial);
            utility.Cleanup();
        }

        /// <summary>시전자와 적을 모형으로 바꾼다. null이면 캡슐·큐브를 쓴다.</summary>
        /// <param name="casterPrefab">시전자 모형 프리팹</param>
        /// <param name="enemyPrefab">적 모형 프리팹</param>
        public void SetActors(GameObject casterPrefab, GameObject enemyPrefab)
        {
            if (casterPrefab != sourceCaster)
            {
                if (casterModel != null)
                {
                    Object.DestroyImmediate(casterModel);
                }
                casterModel = casterPrefab != null ? utility.InstantiatePrefabInScene(casterPrefab) : null;
                sourceCaster = casterPrefab;
                head = casterModel != null ? casterModel.transform.Find(MODEL_HEAD) : null;
                muzzle = head != null ? head.Find(MODEL_MUZZLE) : null;
                needsRestart = true;
            }
            if (enemyPrefab != targetPrefab)
            {
                DestroyTargets();
                targetPrefab = enemyPrefab;
                needsRestart = true;
            }
            caster.SetActive(casterModel == null);
        }

        /// <summary>첫 발이 맞은 자리에서 터뜨릴 능력 폭발을 정한다. prefab이 null이면 끈다.</summary>
        /// <param name="prefab">폭발 VFX 프리팹</param>
        /// <param name="scale">VFX 크기 배율</param>
        /// <param name="radius">폭발 반경 (m)</param>
        public void SetBlast(GameObject prefab, float scale, float radius)
        {
            blastRadius = radius;
            if (prefab == blastPrefab && Mathf.Approximately(scale, blastScale))
            {
                return;
            }
            if (blastInstance != null)
            {
                Object.DestroyImmediate(blastInstance);
            }
            blastPrefab = prefab;
            blastScale = scale;
            blastInstance = prefab != null ? CreateScaled(prefab, scale) : null;
            blastParticles = blastInstance != null ? blastInstance.GetComponentsInChildren<ParticleSystem>(true) : Array.Empty<ParticleSystem>();
            if (blastInstance != null)
            {
                blastInstance.SetActive(false);
            }
            needsRestart = true;
        }

        /// <summary>연사 탄과 도착 VFX를 모두 지운다.</summary>
        private void DestroyShots()
        {
            foreach (Shot shot in shots)
            {
                Object.DestroyImmediate(shot.Instance);
                if (shot.Impact != null)
                {
                    Object.DestroyImmediate(shot.Impact);
                }
            }
            shots.Clear();
            sourcePrefab = null;
            sourceImpact = null;
            needsRestart = true;
        }

        /// <summary>세운 적 모형을 모두 지운다.</summary>
        private void DestroyTargets()
        {
            foreach (GameObject go in targets)
            {
                Object.DestroyImmediate(go);
            }
            targets.Clear();
        }

        #endregion

        #region 그리기

        /// <summary>지난번 시간부터 time까지 탄을 궤적대로 조금씩 옮기며 파티클을 이어서 돌리고, 도착하면 도착 VFX를 터뜨려 rect에 그린다.</summary>
        /// <param name="rect">그릴 영역</param>
        /// <param name="vfx">그릴 VFX 데이터, 없으면 시전자와 적만 그린다</param>
        /// <param name="time">재생 시작 후 경과 시간 (초)</param>
        public void Draw(Rect rect, SkillVfxData vfx, float time)
        {
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }
            SyncTargets(vfx);
            LayoutScene(vfx);
            SyncShots(vfx);
            if (vfx == null)
            {
                needsRestart = true;
            }
            else
            {
                if (needsRestart || time < lastTime)
                {
                    Restart();
                }
                int steps = Mathf.Min(MAX_STEPS, Mathf.CeilToInt((time - lastTime) / STEP));
                float step = steps > 0 ? (time - lastTime) / steps : 0f;
                for (int i = 0; i < steps; i++)
                {
                    float next = lastTime + step;
                    foreach (Shot shot in shots)
                    {
                        StepShot(shot, vfx, lastTime - shot.StartTime, next - shot.StartTime);
                    }
                    StepBlast(vfx, lastTime - vfx.Duration, next - vfx.Duration);
                    lastTime = next;
                }
                foreach (Shot shot in shots)
                {
                    float local = time - shot.StartTime;
                    shot.Instance.SetActive(local >= 0f && local <= vfx.Duration);
                    if (shot.Impact != null)
                    {
                        shot.Impact.SetActive(local >= vfx.Duration && local <= vfx.Duration + vfx.ImpactLifetime);
                    }
                }
                float blastTime = time - vfx.Duration;
                bool blasting = blastInstance != null && blastTime >= 0f && blastTime <= BLAST_LIFETIME;
                if (blastInstance != null)
                {
                    blastInstance.SetActive(blasting);
                }
                blastRing.gameObject.SetActive(blasting);
                if (blasting)
                {
                    DrawRing(blastRing, GetGroundPoint(), blastRadius);
                }
            }
            utility.BeginPreview(rect, GUIStyle.none);
            utility.camera.Render();
            Texture texture = utility.EndPreview();
            GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill, false);
        }

        /// <summary>시전자·적·카메라를 배치하고, 포탑 머리를 적 쪽으로 돌리고, 광역이면 반경 원을 그린다.</summary>
        /// <param name="vfx">VFX 데이터</param>
        private void LayoutScene(SkillVfxData vfx)
        {
            caster.transform.position = new Vector3(0f, 1f, 0f);
            target.transform.position = new Vector3(0f, 0.5f, TargetDistance);
            if (casterModel != null)
            {
                casterModel.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            }
            float radius = vfx != null ? vfx.Radius : 0f;
            for (int i = 0; i < targets.Count; i++)
            {
                float side = i == 0 ? 0f : i == 1 ? radius * 0.75f : -(radius + 0.6f);   // 가운데, 원 안, 원 밖
                targets[i].transform.SetPositionAndRotation(new Vector3(side, 0f, TargetDistance), Quaternion.Euler(0f, 180f, 0f));
            }
            FaceHead();
            Vector3 center = (GetSelfPoint() + GetTargetPoint()) * 0.5f;
            Vector3 cameraPosition = center + new Vector3(-TargetDistance * 0.9f, TargetDistance * 0.45f, -TargetDistance * 0.15f);
            utility.camera.transform.SetPositionAndRotation(cameraPosition, Quaternion.LookRotation(center - cameraPosition));
            bool area = vfx != null && !vfx.IsLine;
            ring.gameObject.SetActive(area);
            if (area)
            {
                DrawRing(ring, GetGroundPoint(), radius);
            }
        }

        /// <summary>Turret처럼 포탑 머리를 적 쪽으로 수평으로 돌린다.</summary>
        private void FaceHead()
        {
            if (head == null)
            {
                return;
            }
            Vector3 look = GetTargetPoint() - head.position;
            look.y = 0f;
            if (look.sqrMagnitude > 0.001f)
            {
                head.rotation = Quaternion.LookRotation(look);
            }
        }

        /// <summary>땅 위에 반경 원을 그린다.</summary>
        /// <param name="line">그릴 선</param>
        /// <param name="center">원 중심 (땅)</param>
        /// <param name="radius">반경 (m)</param>
        private static void DrawRing(LineRenderer line, Vector3 center, float radius)
        {
            for (int i = 0; i < RING_SEGMENTS; i++)
            {
                float angle = i * Mathf.PI * 2f / RING_SEGMENTS;
                line.SetPosition(i, center + new Vector3(Mathf.Cos(angle) * radius, 0.02f, Mathf.Sin(angle) * radius));
            }
        }

        #endregion

        #region 발사 되풀이

        /// <summary>연사·도착 VFX·능력 폭발이 다 끝나고 잠깐 쉬는 데까지의 한 바퀴 길이를 구한다.</summary>
        /// <param name="vfx">VFX 데이터</param>
        /// <returns>한 바퀴 길이 (초)</returns>
        public float GetLoopLength(SkillVfxData vfx)
        {
            float after = vfx.ImpactLifetime;
            if (blastPrefab != null)
            {
                after = Mathf.Max(after, BLAST_LIFETIME);
            }
            return (TotalShots(vfx) - 1) * ShotGap(vfx) + vfx.Duration + after + LOOP_PAUSE;
        }

        /// <summary>능력 연사 수에 데이터의 연발 수를 곱한 전체 발 수를 구한다.</summary>
        /// <param name="vfx">VFX 데이터</param>
        /// <returns>미리보기로 쏠 발 수</returns>
        private int TotalShots(SkillVfxData vfx)
        {
            return shotCount * vfx.ShotsPerCast;
        }

        /// <summary>발 사이 간격을 구한다, 데이터가 연발이면 그 간격을 쓴다.</summary>
        /// <param name="vfx">VFX 데이터</param>
        /// <returns>간격 (초)</returns>
        private static float ShotGap(SkillVfxData vfx)
        {
            return vfx.ShotsPerCast > 1 ? vfx.ShotInterval : SHOT_INTERVAL;
        }

        /// <summary>탄·도착 VFX를 연사 수만큼 맞추고, 프리팹이나 크기가 바뀌었으면 다시 만든다.</summary>
        /// <param name="vfx">VFX 데이터</param>
        private void SyncShots(SkillVfxData vfx)
        {
            GameObject prefab = vfx != null ? vfx.Prefab : null;
            GameObject impact = vfx != null ? vfx.ImpactPrefab : null;
            float scale = vfx != null ? vfx.Scale : 1f;
            float impactScale = vfx != null ? vfx.ImpactScale : 1f;
            int count = vfx != null ? TotalShots(vfx) : 0;
            if (shots.Count == count && prefab == sourcePrefab && impact == sourceImpact
                && Mathf.Approximately(scale, sourceScale) && Mathf.Approximately(impactScale, sourceImpactScale))
            {
                return;
            }
            DestroyShots();
            sourcePrefab = prefab;
            sourceImpact = impact;
            sourceScale = scale;
            sourceImpactScale = impactScale;
            for (int i = 0; i < count; i++)
            {
                GameObject instance = prefab != null ? CreateScaled(prefab, scale) : CreateFallback();
                GameObject impactInstance = impact != null ? CreateScaled(impact, impactScale) : null;
                shots.Add(new Shot
                {
                    Instance = instance,
                    Particles = instance.GetComponentsInChildren<ParticleSystem>(true),
                    Impact = impactInstance,
                    ImpactParticles = impactInstance != null ? impactInstance.GetComponentsInChildren<ParticleSystem>(true) : Array.Empty<ParticleSystem>(),
                    StartTime = i * ShotGap(vfx),
                    AimOffset = i == 0 ? Vector3.zero : new Vector3(Mathf.Sin(i * 2.4f) * 0.12f, Mathf.Cos(i * 1.7f) * 0.1f, 0f),
                });
            }
            needsRestart = true;
        }

        /// <summary>적 모형을 광역이면 3개(가운데·원 안·원 밖), 아니면 1개 세운다. 모형이 없으면 큐브를 쓴다.</summary>
        /// <param name="vfx">VFX 데이터</param>
        private void SyncTargets(SkillVfxData vfx)
        {
            int count = targetPrefab == null ? 0 : vfx != null && !vfx.IsLine ? 3 : 1;
            if (targets.Count != count)
            {
                DestroyTargets();
                for (int i = 0; i < count; i++)
                {
                    targets.Add(utility.InstantiatePrefabInScene(targetPrefab));
                }
                needsRestart = true;
            }
            target.SetActive(targets.Count == 0);
        }

        /// <summary>모든 탄·도착 VFX·능력 폭발을 끄고 파티클을 비워 처음부터 돌릴 준비를 한다.</summary>
        private void Restart()
        {
            foreach (Shot shot in shots)
            {
                shot.Instance.SetActive(false);
                if (shot.Impact != null)
                {
                    shot.Impact.SetActive(false);
                }
            }
            if (blastInstance != null)
            {
                blastInstance.SetActive(false);
            }
            lastTime = -0.0001f;   // 첫 발이 0초 칸에서 시작하게 살짝 앞에서 출발
            needsRestart = false;
        }

        /// <summary>한 발을 한 칸 진행한다: 쏜 순간 파티클을 비우고 시작, 날아가는 동안 궤적을 따라 옮기고, 도착한 순간 도착 VFX를 시작해 이어서 돌린다.</summary>
        /// <param name="shot">진행할 발</param>
        /// <param name="vfx">VFX 데이터</param>
        /// <param name="from">칸 시작 시간 (그 발 기준, 초)</param>
        /// <param name="to">칸 끝 시간 (그 발 기준, 초)</param>
        private void StepShot(Shot shot, SkillVfxData vfx, float from, float to)
        {
            if (to < 0f)
            {
                return;
            }
            Vector3 self = GetSelfPoint();
            Vector3 aim = GetTargetPoint() + shot.AimOffset;
            if (from < 0f)
            {
                shot.Instance.SetActive(true);
                PlaceShot(shot, vfx, self, aim, 0f);
                Simulate(shot.Particles, 0f, true);
                from = 0f;
            }
            if (from < vfx.Duration)
            {
                float end = Mathf.Min(to, vfx.Duration);
                PlaceShot(shot, vfx, self, aim, end);
                Simulate(shot.Particles, end - from, false);
            }
            if (shot.Impact == null || to < vfx.Duration)
            {
                return;
            }
            if (from <= vfx.Duration)
            {
                shot.Impact.transform.position = PullToCamera(aim);
                shot.Impact.SetActive(true);
                Simulate(shot.ImpactParticles, 0f, true);
                Simulate(shot.ImpactParticles, to - vfx.Duration, false);
            }
            else
            {
                Simulate(shot.ImpactParticles, to - from, false);
            }
        }

        /// <summary>첫 발이 도착한 순간 그 자리에서 능력 폭발을 시작하고 이어서 돌린다.</summary>
        /// <param name="vfx">VFX 데이터</param>
        /// <param name="from">칸 시작 시간 (도착 기준, 초)</param>
        /// <param name="to">칸 끝 시간 (도착 기준, 초)</param>
        private void StepBlast(SkillVfxData vfx, float from, float to)
        {
            if (blastInstance == null || to < 0f)
            {
                return;
            }
            if (from < 0f)
            {
                blastInstance.transform.position = PullToCamera(GetTargetPoint());
                blastInstance.SetActive(true);
                Simulate(blastParticles, 0f, true);
                Simulate(blastParticles, to, false);
            }
            else
            {
                Simulate(blastParticles, to - from, false);
            }
        }

        /// <summary>탄을 궤적의 그 시간 위치에 두고 진행 방향을 보게 한다.</summary>
        /// <param name="shot">옮길 발</param>
        /// <param name="vfx">움직임 데이터</param>
        /// <param name="self">쏘는 점</param>
        /// <param name="aim">닿는 점</param>
        /// <param name="time">그 발의 경과 시간 (초)</param>
        private static void PlaceShot(Shot shot, SkillVfxData vfx, Vector3 self, Vector3 aim, float time)
        {
            float t = time / vfx.Duration;
            Vector3 position = SkillMotion.Evaluate(vfx, self, aim, t);
            Vector3 ahead = SkillMotion.Evaluate(vfx, self, aim, t + 0.01f);
            Vector3 direction = ahead - position;
            Quaternion rotation = direction.sqrMagnitude > 0.000001f ? Quaternion.LookRotation(direction) : Quaternion.LookRotation(aim - self);
            shot.Instance.transform.SetPositionAndRotation(position, rotation);
        }

        /// <summary>파티클을 이어서 돌리거나, 비우고 처음부터 시작한다.</summary>
        /// <param name="particles">돌릴 파티클</param>
        /// <param name="step">이어서 돌릴 시간 (초)</param>
        /// <param name="restart">비우고 처음부터 시작할지</param>
        private static void Simulate(ParticleSystem[] particles, float step, bool restart)
        {
            foreach (ParticleSystem particle in particles)
            {
                particle.Simulate(step, false, restart, false);
            }
        }

        #endregion

        #region 자리 구하기

        /// <summary>적에 가리지 않게 점을 카메라 쪽으로 적 크기만큼 당긴다.</summary>
        /// <param name="point">당길 점</param>
        /// <returns>당긴 점</returns>
        private Vector3 PullToCamera(Vector3 point)
        {
            Vector3 toCamera = (utility.camera.transform.position - point).normalized;
            return point + toCamera * GetBounds(targets.Count > 0 ? targets[0] : target).extents.magnitude;
        }

        /// <summary>VFX가 나가는 점: 포탑 모형이면 포구, 포구가 없으면 모형 위쪽, 모형이 없으면 캡슐 손 높이.</summary>
        /// <returns>월드 위치</returns>
        private Vector3 GetSelfPoint()
        {
            if (muzzle != null)
            {
                return muzzle.position;
            }
            if (casterModel == null)
            {
                return new Vector3(0f, 1.5f, 0f);
            }
            Bounds bounds = GetBounds(casterModel);
            return bounds.center + Vector3.up * bounds.extents.y * 0.5f;
        }

        /// <summary>VFX가 닿는 점: 가운데 적의 가운데.</summary>
        /// <returns>월드 위치</returns>
        private Vector3 GetTargetPoint()
        {
            return targets.Count > 0 ? GetBounds(targets[0]).center : new Vector3(0f, 0.5f, TargetDistance);
        }

        /// <summary>가운데 적의 발밑 (반경 원 중심).</summary>
        /// <returns>월드 위치</returns>
        private Vector3 GetGroundPoint()
        {
            return new Vector3(0f, 0f, TargetDistance);
        }

        /// <summary>오브젝트 렌더러를 모두 감싸는 범위를 구한다.</summary>
        /// <param name="go">잴 오브젝트</param>
        /// <returns>월드 범위, 렌더러가 없으면 위치만</returns>
        private static Bounds GetBounds(GameObject go)
        {
            Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                return new Bounds(go.transform.position, Vector3.zero);
            }
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
            }
            return bounds;
        }

        #endregion

        #region 오브젝트 만들기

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

        /// <summary>프리팹이 없을 때 탄 대신 보여줄 구체를 만든다.</summary>
        /// <returns>만든 구체</returns>
        private GameObject CreateFallback()
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = fallbackMaterial;
            go.transform.localScale = Vector3.one * FALLBACK_SCALE;
            utility.AddSingleGO(go);
            return go;
        }

        /// <summary>땅에 깔 원 선을 만든다.</summary>
        /// <param name="color">선 색</param>
        /// <returns>만든 선</returns>
        private LineRenderer CreateRing(Color color)
        {
            GameObject go = new GameObject("Ring");
            LineRenderer line = go.AddComponent<LineRenderer>();
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            Material material = new Material(shader) { color = color, hideFlags = HideFlags.HideAndDontSave };
            material.SetColor("_BaseColor", color);
            line.sharedMaterial = material;
            line.loop = true;
            line.useWorldSpace = true;
            line.positionCount = RING_SEGMENTS;
            line.widthMultiplier = 0.03f;
            utility.AddSingleGO(go);
            go.SetActive(false);
            return line;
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

        #endregion
    }
}
