using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace ResourceSystem.Tests
{
    // ResourceLoader 라벨 단위 로드·해제 규칙 검증 (실제 Addressables 사용)
    public class ResourceLoaderTests
    {
        private const string TestLabel = "TestLabel";
        private const string TextAddressA = "Tests/ResourceLoaderTestAsset";
        private const string TextAddressB = "Tests/ResourceLoaderTestAssetB";
        private const string SpriteAddress = "Tests/ResourceLoaderTestSprite";

        private ResourceLoader loader;

        [SetUp]
        public void SetUp()
        {
            loader = new ResourceLoader();
        }

        [TearDown]
        public void TearDown()
        {
            loader.ReleaseAll();
        }

        // 라벨을 로드하면 라벨에 속한 에셋이 주소와 함께 전부 반환된다
        [UnityTest]
        public IEnumerator LoadAsync_Label_ReturnsAllAssetsWithAddresses() => UniTask.ToCoroutine(async () =>
        {
            IReadOnlyList<(string address, Object asset)> assets = await loader.LoadAsync(TestLabel);

            Assert.AreEqual("resource loader test", Find<TextAsset>(assets, TextAddressA).text);
            Assert.AreEqual("resource loader test b", Find<TextAsset>(assets, TextAddressB).text);
            Assert.IsNotNull(Find<Texture2D>(assets, SpriteAddress));
            Assert.IsTrue(loader.IsLoaded(TestLabel));
        });

        // Sprite로 쓰는 텍스처는 같은 주소로 Sprite도 함께 반환된다
        [UnityTest]
        public IEnumerator LoadAsync_SpriteTexture_AlsoReturnsSprite() => UniTask.ToCoroutine(async () =>
        {
            IReadOnlyList<(string address, Object asset)> assets = await loader.LoadAsync(TestLabel);

            Assert.IsNotNull(Find<Sprite>(assets, SpriteAddress));
        });

        // 같은 라벨을 다시 로드하면 같은 결과를 받고 핸들은 1개다 (Release 1번에 해제)
        [UnityTest]
        public IEnumerator LoadAsync_SameLabelTwice_SharesSingleHandle() => UniTask.ToCoroutine(async () =>
        {
            IReadOnlyList<(string address, Object asset)> first = await loader.LoadAsync(TestLabel);
            IReadOnlyList<(string address, Object asset)> second = await loader.LoadAsync(TestLabel);

            Assert.AreSame(first, second);
            loader.Release(TestLabel);
            Assert.IsFalse(loader.IsLoaded(TestLabel));
        });

        // 같은 라벨을 동시에 로드해도 같은 결과를 공유한다
        [UnityTest]
        public IEnumerator LoadAsync_SameLabelConcurrently_SharesResult() => UniTask.ToCoroutine(async () =>
        {
            UniTask<IReadOnlyList<(string address, Object asset)>> first = loader.LoadAsync(TestLabel);
            UniTask<IReadOnlyList<(string address, Object asset)>> second = loader.LoadAsync(TestLabel);

            (IReadOnlyList<(string address, Object asset)> a, IReadOnlyList<(string address, Object asset)> b) = await UniTask.WhenAll(first, second);

            Assert.AreSame(a, b);
        });

        // Release한 뒤 다시 로드하면 새로 로드된다
        [UnityTest]
        public IEnumerator Release_ThenLoad_LoadsAgain() => UniTask.ToCoroutine(async () =>
        {
            await loader.LoadAsync(TestLabel);
            loader.Release(TestLabel);

            IReadOnlyList<(string address, Object asset)> assets = await loader.LoadAsync(TestLabel);

            Assert.IsTrue(loader.IsLoaded(TestLabel));
            Assert.IsNotNull(Find<TextAsset>(assets, TextAddressA));
        });

        // 없는 라벨을 로드하면 예외를 던지고 등록되지 않는다
        [UnityTest]
        public IEnumerator LoadAsync_UnknownLabel_ThrowsAndNotLoaded() => UniTask.ToCoroutine(async () =>
        {
            LogAssert.ignoreFailingMessages = true;
            bool thrown = false;
            try
            {
                await loader.LoadAsync("NoSuchLabel");
            }
            catch (Exception)
            {
                thrown = true;
            }

            Assert.IsTrue(thrown);
            Assert.IsFalse(loader.IsLoaded("NoSuchLabel"));
        });

        // ReleaseAll하면 로드된 라벨이 모두 해제된다
        [UnityTest]
        public IEnumerator ReleaseAll_ReleasesEveryLabel() => UniTask.ToCoroutine(async () =>
        {
            await loader.LoadAsync(TestLabel);

            loader.ReleaseAll();

            Assert.IsFalse(loader.IsLoaded(TestLabel));
        });

        private static T Find<T>(IReadOnlyList<(string address, Object asset)> assets, string address) where T : Object
        {
            return assets.Where(pair => pair.address == address).Select(pair => pair.asset).OfType<T>().FirstOrDefault();
        }
    }
}
