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
        private const string TEST_LABEL = "TestLabel";
        private const string TEXT_ADDRESS_A = "Tests/ResourceLoaderTestAsset";
        private const string TEXT_ADDRESS_B = "Tests/ResourceLoaderTestAssetB";
        private const string SPRITE_ADDRESS = "Tests/ResourceLoaderTestSprite";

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
            IReadOnlyList<(string address, Object asset)> assets = await loader.LoadAsync(TEST_LABEL);

            Assert.AreEqual("resource loader test", Find<TextAsset>(assets, TEXT_ADDRESS_A).text);
            Assert.AreEqual("resource loader test b", Find<TextAsset>(assets, TEXT_ADDRESS_B).text);
            Assert.IsNotNull(Find<Texture2D>(assets, SPRITE_ADDRESS));
            Assert.IsTrue(loader.IsLoaded(TEST_LABEL));
        });

        // Sprite로 쓰는 텍스처는 같은 주소로 Sprite도 함께 반환된다
        [UnityTest]
        public IEnumerator LoadAsync_SpriteTexture_AlsoReturnsSprite() => UniTask.ToCoroutine(async () =>
        {
            IReadOnlyList<(string address, Object asset)> assets = await loader.LoadAsync(TEST_LABEL);

            Assert.IsNotNull(Find<Sprite>(assets, SPRITE_ADDRESS));
        });

        // 같은 라벨을 다시 로드하면 같은 결과를 받고 핸들은 1개다 (Release 1번에 해제)
        [UnityTest]
        public IEnumerator LoadAsync_SameLabelTwice_SharesSingleHandle() => UniTask.ToCoroutine(async () =>
        {
            IReadOnlyList<(string address, Object asset)> first = await loader.LoadAsync(TEST_LABEL);
            IReadOnlyList<(string address, Object asset)> second = await loader.LoadAsync(TEST_LABEL);

            Assert.AreSame(first, second);
            loader.Release(TEST_LABEL);
            Assert.IsFalse(loader.IsLoaded(TEST_LABEL));
        });

        // 같은 라벨을 동시에 로드해도 같은 결과를 공유한다
        [UnityTest]
        public IEnumerator LoadAsync_SameLabelConcurrently_SharesResult() => UniTask.ToCoroutine(async () =>
        {
            UniTask<IReadOnlyList<(string address, Object asset)>> first = loader.LoadAsync(TEST_LABEL);
            UniTask<IReadOnlyList<(string address, Object asset)>> second = loader.LoadAsync(TEST_LABEL);

            (IReadOnlyList<(string address, Object asset)> a, IReadOnlyList<(string address, Object asset)> b) = await UniTask.WhenAll(first, second);

            Assert.AreSame(a, b);
        });

        // Release한 뒤 다시 로드하면 새로 로드된다
        [UnityTest]
        public IEnumerator Release_ThenLoad_LoadsAgain() => UniTask.ToCoroutine(async () =>
        {
            await loader.LoadAsync(TEST_LABEL);
            loader.Release(TEST_LABEL);

            IReadOnlyList<(string address, Object asset)> assets = await loader.LoadAsync(TEST_LABEL);

            Assert.IsTrue(loader.IsLoaded(TEST_LABEL));
            Assert.IsNotNull(Find<TextAsset>(assets, TEXT_ADDRESS_A));
        });

        // 없는 라벨을 로드하면 예외 없이 경고를 남기고 빈 목록을 반환한다
        [UnityTest]
        public IEnumerator LoadAsync_UnknownLabel_WarnsAndReturnsEmpty() => UniTask.ToCoroutine(async () =>
        {
            LogAssert.Expect(LogType.Warning, "[ResourceLoader] No assets for label 'NoSuchLabel'.");

            IReadOnlyList<(string address, Object asset)> assets = await loader.LoadAsync("NoSuchLabel");

            Assert.AreEqual(0, assets.Count);
        });

        // ReleaseAll하면 로드된 라벨이 모두 해제된다
        [UnityTest]
        public IEnumerator ReleaseAll_ReleasesEveryLabel() => UniTask.ToCoroutine(async () =>
        {
            await loader.LoadAsync(TEST_LABEL);

            loader.ReleaseAll();

            Assert.IsFalse(loader.IsLoaded(TEST_LABEL));
        });

        private static T Find<T>(IReadOnlyList<(string address, Object asset)> assets, string address) where T : Object
        {
            return assets.Where(pair => pair.address == address).Select(pair => pair.asset).OfType<T>().FirstOrDefault();
        }
    }
}
