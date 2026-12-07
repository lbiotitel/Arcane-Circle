using System;
using System.Collections;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace ResourceSystem.Tests
{
    // ResourceTable 라벨 로드·타입별 조회·해제 규칙 검증 (가짜 로더 사용)
    public class ResourceTableTests
    {
        private FakeLoader loader;
        private ResourceTable table;
        private Texture2D texture;
        private Sprite sprite;
        private GameObject prefab;

        [SetUp]
        public void SetUp()
        {
            texture = new Texture2D(4, 4);
            sprite = Sprite.Create(texture, new Rect(0, 0, 4, 4), Vector2.zero);
            prefab = new GameObject("prefab");
            loader = new FakeLoader();
            loader.labels["Stage1"] = new List<(string, Object)> { ("Tex", texture), ("Tex", sprite), ("Prefab", prefab) };
            loader.labels["Stage2"] = new List<(string, Object)> { ("Prefab", prefab) };
            table = new ResourceTable(loader);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(sprite);
            Object.DestroyImmediate(texture);
            Object.DestroyImmediate(prefab);
        }

        // 라벨을 로드하면 각 에셋을 타입과 주소로 꺼낼 수 있다 (같은 주소의 다른 타입 포함)
        [UnityTest]
        public IEnumerator LoadAsync_Label_StoresEachAssetByTypeAndAddress() => UniTask.ToCoroutine(async () =>
        {
            await table.LoadAsync("Stage1");

            Assert.AreSame(texture, table.Get<Texture2D>("Tex"));
            Assert.AreSame(sprite, table.Get<Sprite>("Tex"));
            Assert.AreSame(prefab, table.Get<GameObject>("Prefab"));
        });

        // 타입이 다르거나 없는 주소면 TryGet이 false를 반환한다
        [UnityTest]
        public IEnumerator TryGet_WrongTypeOrMissing_ReturnsFalse() => UniTask.ToCoroutine(async () =>
        {
            await table.LoadAsync("Stage1");

            Assert.IsFalse(table.TryGet("Prefab", out Texture2D _));
            Assert.IsFalse(table.TryGet("Missing", out GameObject _));
        });

        // 없는 주소를 Get하면 주소가 담긴 예외를 던진다
        [Test]
        public void Get_Missing_ThrowsWithAddress()
        {
            KeyNotFoundException exception = Assert.Throws<KeyNotFoundException>(() => table.Get<GameObject>("Missing"));

            StringAssert.Contains("Missing", exception.Message);
        }

        // 같은 라벨을 두 번 로드해도 로더는 1번만 호출된다
        [UnityTest]
        public IEnumerator LoadAsync_SameLabelTwice_CallsLoaderOnce() => UniTask.ToCoroutine(async () =>
        {
            await table.LoadAsync("Stage1");
            await table.LoadAsync("Stage1");

            Assert.AreEqual(1, loader.loadCalls.Count);
        });

        // 같은 라벨을 동시에 로드해도 로더는 1번만 호출되고 둘 다 완료된다
        [UnityTest]
        public IEnumerator LoadAsync_SameLabelConcurrently_CallsLoaderOnce() => UniTask.ToCoroutine(async () =>
        {
            loader.pending = new UniTaskCompletionSource();

            UniTask first = table.LoadAsync("Stage1");
            UniTask second = table.LoadAsync("Stage1");
            loader.pending.TrySetResult();
            await UniTask.WhenAll(first, second);

            Assert.AreEqual(1, loader.loadCalls.Count);
            Assert.AreSame(prefab, table.Get<GameObject>("Prefab"));
        });

        // Unload하면 그 라벨의 항목이 모두 빠지고 로더 Release가 1번 호출된다
        [UnityTest]
        public IEnumerator Unload_Label_RemovesEntriesAndReleasesOnce() => UniTask.ToCoroutine(async () =>
        {
            await table.LoadAsync("Stage1");

            table.Unload("Stage1");

            Assert.IsFalse(table.TryGet("Tex", out Texture2D _));
            Assert.IsFalse(table.TryGet("Tex", out Sprite _));
            Assert.IsFalse(table.TryGet("Prefab", out GameObject _));
            CollectionAssert.AreEqual(new[] { "Stage1" }, loader.releaseCalls);
        });

        // 두 라벨에 같은 주소가 있으면 한 라벨을 Unload해도 다른 라벨의 항목은 남는다
        [UnityTest]
        public IEnumerator Unload_SharedAddress_KeepsEntryForOtherLabel() => UniTask.ToCoroutine(async () =>
        {
            await table.LoadAsync("Stage1");
            await table.LoadAsync("Stage2");

            table.Unload("Stage1");

            Assert.AreSame(prefab, table.Get<GameObject>("Prefab"));
            Assert.IsFalse(table.TryGet("Tex", out Texture2D _));
        });

        // 로드되지 않은 라벨을 Unload하면 아무 일도 없다
        [Test]
        public void Unload_NotLoaded_DoesNothing()
        {
            table.Unload("Stage1");

            Assert.IsEmpty(loader.releaseCalls);
        }

        // 로더가 실패하면 예외가 전달되고 아무것도 등록되지 않는다
        [UnityTest]
        public IEnumerator LoadAsync_LoaderFails_ThrowsAndRegistersNothing() => UniTask.ToCoroutine(async () =>
        {
            bool thrown = false;
            try
            {
                await table.LoadAsync("Unknown");
            }
            catch (InvalidOperationException)
            {
                thrown = true;
            }

            Assert.IsTrue(thrown);
            Assert.IsFalse(table.TryGet("Prefab", out GameObject _));
        });

        // Clear하면 로드된 모든 라벨을 Release하고 테이블이 비워진다
        [UnityTest]
        public IEnumerator Clear_ReleasesAllLabelsAndEmpties() => UniTask.ToCoroutine(async () =>
        {
            await table.LoadAsync("Stage1");
            await table.LoadAsync("Stage2");

            table.Clear();

            CollectionAssert.AreEquivalent(new[] { "Stage1", "Stage2" }, loader.releaseCalls);
            Assert.IsFalse(table.TryGet("Prefab", out GameObject _));
        });

        // 테스트용 가짜 로더, 라벨별 결과를 돌려주고 호출 기록을 남긴다
        private class FakeLoader : IResourceLoader
        {
            public readonly Dictionary<string, List<(string address, Object asset)>> labels = new Dictionary<string, List<(string address, Object asset)>>();
            public readonly List<string> loadCalls = new List<string>();
            public readonly List<string> releaseCalls = new List<string>();
            public UniTaskCompletionSource pending;

            public async UniTask<IReadOnlyList<(string address, Object asset)>> LoadAsync(string label)
            {
                loadCalls.Add(label);
                if (pending != null)
                {
                    await pending.Task;
                }
                if (!labels.TryGetValue(label, out List<(string address, Object asset)> assets))
                {
                    throw new InvalidOperationException($"No label '{label}'.");
                }
                return assets;
            }

            public void Release(string label)
            {
                releaseCalls.Add(label);
            }
        }
    }
}
