using NUnit.Framework;
using UISystem;
using UnityEngine;

namespace RunSystem.Tests
{
    // ModelPicker가 비스듬히 볼 때 보이는 모형을 고르는지 검증
    public class ModelPickerTests
    {
        private const float CELL = 0.7f;
        private const float TALL_HEIGHT = 2f;
        private const float SHORT_HEIGHT = 0.4f;
        private const float VIEW_DISTANCE = 45f;
        private const float TOLERANCE = 0.01f;
        private static readonly Quaternion prepView = Quaternion.Euler(30f, -45f, 0f);

        private GameObject tall;
        private GameObject low;

        // 앞에 키 큰 기물, 그 바로 뒤 대각선 칸에 낮은 기물을 둔다
        [SetUp]
        public void SetUp()
        {
            tall = CreatePiece(Vector3.zero, TALL_HEIGHT);
            low = CreatePiece(new Vector3(-CELL, 0f, CELL), SHORT_HEIGHT);
        }

        // 만든 기물을 지운다
        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(tall);
            Object.DestroyImmediate(low);
        }

        // 뒤 칸 바닥과 겹쳐 보이는 키 큰 기물의 윗부분을 가리키면 키 큰 기물이 더 가깝다
        [Test]
        public void TryHit_TopOfTallPiece_IsNearerThanPieceBehind()
        {
            Ray ray = LookAt(low.transform.position + Vector3.up * SHORT_HEIGHT);
            Assert.IsTrue(ModelPicker.TryHit(tall.transform, ray, out float tallDistance));
            Assert.IsTrue(ModelPicker.TryHit(low.transform, ray, out float lowDistance));
            Assert.Less(tallDistance, lowDistance);
        }

        // 모형 옆 빈 곳을 가리키면 닿지 않는다
        [Test]
        public void TryHit_BesideModel_ReturnsFalse()
        {
            Assert.IsFalse(ModelPicker.TryHit(tall.transform, LookAt(new Vector3(CELL * 3f, 0f, CELL * 3f)), out _));
        }

        // 들어서 숨긴 기물은 잡히지 않는다
        [Test]
        public void TryHit_HiddenRenderer_ReturnsFalse()
        {
            Renderer renderer = tall.GetComponentInChildren<Renderer>();
            renderer.enabled = false;
            Assert.IsFalse(ModelPicker.TryHit(tall.transform, LookAt(Vector3.up), out _));
        }

        // 크기를 바꾼 모형도 거리가 월드 단위로 나온다
        [Test]
        public void TryHit_ScaledModel_ReturnsWorldDistance()
        {
            Ray ray = new Ray(new Vector3(0f, 10f, 0f), Vector3.down);
            Assert.IsTrue(ModelPicker.TryHit(tall.transform, ray, out float distance));
            Assert.AreEqual(10f - TALL_HEIGHT, distance, TOLERANCE);
        }

        // 준비 화면 각도로 그 점을 지나는 광선을 만든다
        private static Ray LookAt(Vector3 point)
        {
            Vector3 forward = prepView * Vector3.forward;
            return new Ray(point - forward * VIEW_DISTANCE, forward);
        }

        // 바닥에 선 상자 모형을 만든다
        private static GameObject CreatePiece(Vector3 position, float height)
        {
            GameObject root = new GameObject("Piece");
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.SetParent(root.transform, false);
            box.transform.localPosition = Vector3.up * height * 0.5f;
            box.transform.localScale = new Vector3(CELL, height, CELL);
            root.transform.position = position;
            return root;
        }
    }
}
