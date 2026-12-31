using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace UISystem
{
    // 3D 기물 하나의 빛나는 아웃라인, 켜져 있는 동안 주인이 프레임마다 Draw를 부른다
    public class PieceOutline
    {
        private const float PULSE_SPEED = 5f;        // 밝기가 오가는 빠르기 (라디안/초)
        private const float PULSE_DIM = 0.7f;        // 가장 어두울 때 밝기
        private const float SWAP_SPEED = 2.5f;       // 두 색이 번갈아 바뀌는 빠르기 (라디안/초)

        private static readonly int colorId = Shader.PropertyToID("_Color");
        private static readonly Dictionary<Mesh, Mesh> shells = new Dictionary<Mesh, Mesh>();   // 모형마다 한 번 만든 껍데기

        private readonly Material mask;    // 기물 모양을 스텐실에 적는 재질
        private readonly Material shell;   // 모양 바깥에 색을 칠하는 재질

        private readonly List<MeshFilter> targets = new List<MeshFilter>();
        private Color color;
        private Color swapColor;

        /// <summary>기물마다 다른 번호로 재질 둘을 만든다.</summary>
        /// <param name="source">아웃라인 재질</param>
        /// <param name="number">스텐실 번호 (1부터)</param>
        public PieceOutline(Material source, int number)
        {
            mask = Create(source, number, CompareFunction.Always, StencilOp.Replace, 0, (int)RenderQueue.Transparent + 10);
            mask.SetFloat("_Width", 0f);
            shell = Create(source, number, CompareFunction.NotEqual, StencilOp.Keep, (int)ColorWriteMask.All, (int)RenderQueue.Transparent + 20);
        }

        /// <summary>재질을 복사해 스텐실과 그리는 순서를 정한다.</summary>
        /// <param name="source">원래 재질</param>
        /// <param name="number">스텐실 번호</param>
        /// <param name="compare">스텐실 비교</param>
        /// <param name="pass">통과했을 때 할 일</param>
        /// <param name="colorMask">쓸 색 채널</param>
        /// <param name="queue">그리는 순서</param>
        /// <returns>만든 재질</returns>
        private static Material Create(Material source, int number, CompareFunction compare, StencilOp pass, int colorMask, int queue)
        {
            Material material = new Material(source) { renderQueue = queue };
            material.SetFloat("_StencilRef", number);
            material.SetFloat("_StencilComp", (float)compare);
            material.SetFloat("_StencilPass", (float)pass);
            material.SetFloat("_ColorMask", colorMask);
            return material;
        }

        /// <summary>모형에 아웃라인을 켠다.</summary>
        /// <param name="model">3D 모형</param>
        /// <param name="main">색</param>
        /// <param name="swap">번갈아 보일 색, 하나면 같은 색</param>
        public void Show(Transform model, Color main, Color swap)
        {
            color = main;
            swapColor = swap;
            model.GetComponentsInChildren(targets);
        }

        /// <summary>아웃라인을 끈다.</summary>
        public void Hide()
        {
            targets.Clear();
        }

        /// <summary>이번 프레임에 모양과 껍데기를 그린다.</summary>
        public void Draw()
        {
            if (targets.Count == 0) return;
            float swap = Mathf.SmoothStep(0f, 1f, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * SWAP_SPEED));
            float pulse = Mathf.Lerp(PULSE_DIM, 1f, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * PULSE_SPEED));
            shell.SetColor(colorId, Color.Lerp(color, swapColor, swap) * pulse);
            RenderParams maskParams = new RenderParams(mask);
            RenderParams shellParams = new RenderParams(shell);
            foreach (MeshFilter target in targets)
            {
                if (target == null || target.sharedMesh == null || !target.gameObject.activeInHierarchy) continue;   // 기물이 다시 만들어지면 사라진다
                Mesh mesh = ShellOf(target.sharedMesh);
                Graphics.RenderMesh(maskParams, mesh, 0, target.transform.localToWorldMatrix);
                Graphics.RenderMesh(shellParams, mesh, 0, target.transform.localToWorldMatrix);
            }
        }

        /// <summary>만든 재질을 지운다.</summary>
        public void Dispose()
        {
            Object.Destroy(mask);
            Object.Destroy(shell);
        }

        /// <summary>같은 자리 꼭짓점의 방향을 모아, 부풀려도 모서리가 벌어지지 않는 껍데기를 만든다.</summary>
        /// <param name="source">원래 모형</param>
        /// <returns>법선에 밀어낼 방향을 담은 껍데기</returns>
        private static Mesh ShellOf(Mesh source)
        {
            if (shells.TryGetValue(source, out Mesh made) && made != null) return made;
            RemoveOrphans();
            Vector3[] points = source.vertices;
            Vector3[] normals = source.normals;
            Dictionary<Vector3, Vector3> sums = new Dictionary<Vector3, Vector3>();
            for (int i = 0; i < points.Length; i++)
            {
                sums.TryGetValue(points[i], out Vector3 sum);
                sums[points[i]] = sum + normals[i];
            }
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 sum = sums[points[i]];
                normals[i] = new Vector3(Mathf.Clamp(sum.x, -1f, 1f), Mathf.Clamp(sum.y, -1f, 1f), Mathf.Clamp(sum.z, -1f, 1f));
            }
            made = new Mesh { name = source.name + "_Shell", indexFormat = source.indexFormat, hideFlags = HideFlags.DontSave };
            made.vertices = points;
            made.normals = normals;
            made.triangles = source.triangles;
            shells[source] = made;
            return made;
        }

        /// <summary>씬을 나가며 원래 모형이 사라진 껍데기를 지운다.</summary>
        private static void RemoveOrphans()
        {
            foreach (Mesh source in new List<Mesh>(shells.Keys))
            {
                if (source != null) continue;
                Object.Destroy(shells[source]);
                shells.Remove(source);
            }
        }
    }
}
