using System;
using System.Collections;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using ResourceSystem;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace SceneSystem.Tests
{
    // SceneController NewTransition 구성·실행 순서·활성 씬·동시 실행·실패 처리 검증 (가짜 로더·오버레이 사용)
    public class SceneControllerTests
    {
        private List<string> log;
        private FakeSceneLoader sceneLoader;
        private FakeOverlay overlay;
        private FakeResourceLoader resourceLoader;
        private ResourceTable resources;
        private SceneController controller;
        private Texture2D texture;

        [SetUp]
        public void SetUp()
        {
            log = new List<string>();
            texture = new Texture2D(1, 1);
            sceneLoader = new FakeSceneLoader(log);
            overlay = new FakeOverlay(log);
            resourceLoader = new FakeResourceLoader(log, texture);
            resources = new ResourceTable(resourceLoader);
            controller = new SceneController(resources, sceneLoader);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(texture);
        }

        // 오버레이 표시 → 씬 언로드 → 리소스 해제 → 안 쓰는 에셋 비우기 → 리소스 로드 → 씬 로드 → 활성 씬 → 오버레이 숨김 순서로 실행된다
        [UnityTest]
        public IEnumerator RunAsync_RunsStepsInOrder() => UniTask.ToCoroutine(async () =>
        {
            controller.SetOverlay(overlay);
            await resources.LoadAsync("Title");
            log.Clear();

            await controller.NewTransition()
                .WithOverlay()
                .LoadResources("Cottage")
                .LoadScene(EScene.RunScene)
                .UnloadScene(EScene.Title)
                .ReleaseResources("Title")
                .RunAsync();

            CollectionAssert.AreEqual(new[]
            {
                "overlay.show",
                "scene.unload:Title",
                "resource.release:Title",
                "asset.unloadUnused",
                "resource.load:Cottage",
                "scene.load:RunScene",
                "scene.active:RunScene",
                "overlay.hide",
            }, log);
        });

        // 오버레이를 쓰지 않으면 Show/Hide가 호출되지 않는다
        [UnityTest]
        public IEnumerator RunAsync_WithoutOverlay_DoesNotTouchOverlay() => UniTask.ToCoroutine(async () =>
        {
            controller.SetOverlay(overlay);

            await controller.NewTransition().LoadScene(EScene.Title).RunAsync();

            CollectionAssert.DoesNotContain(log, "overlay.show");
            CollectionAssert.DoesNotContain(log, "overlay.hide");
        });

        // 마지막으로 로드한 씬이 활성 씬이 된다
        [UnityTest]
        public IEnumerator RunAsync_LastLoadedSceneBecomesActive() => UniTask.ToCoroutine(async () =>
        {
            await controller.NewTransition().LoadScene(EScene.RunScene).LoadScene(EScene.Title).RunAsync();

            Assert.AreEqual(EScene.Title, sceneLoader.activeScene);
        });

        // 활성 씬 유지를 고르면 씬을 로드해도 활성 씬을 바꾸지 않는다
        [UnityTest]
        public IEnumerator RunAsync_KeepActiveScene_DoesNotChangeActive() => UniTask.ToCoroutine(async () =>
        {
            sceneLoader.activeScene = EScene.Title;

            await controller.NewTransition().LoadScene(EScene.RunScene).KeepActiveScene().RunAsync();

            Assert.AreEqual(EScene.Title, sceneLoader.activeScene);
        });

        // 진행 중에 다른 트랜지션을 실행하면 예외를 던지고 끝나면 IsTransitioning이 false가 된다
        [UnityTest]
        public IEnumerator RunAsync_WhileRunning_ThrowsAndResetsAfter() => UniTask.ToCoroutine(async () =>
        {
            sceneLoader.pending = new UniTaskCompletionSource();
            UniTask first = controller.NewTransition().LoadScene(EScene.Title).RunAsync();

            Assert.IsTrue(controller.IsTransitioning);
            bool thrown = false;
            try
            {
                await controller.NewTransition().LoadScene(EScene.RunScene).RunAsync();
            }
            catch (InvalidOperationException)
            {
                thrown = true;
            }

            sceneLoader.pending.TrySetResult();
            await first;

            Assert.IsTrue(thrown);
            Assert.IsFalse(controller.IsTransitioning);
        });

        // 중간 단계(씬 로드)가 실패하면 예외가 전달되고 오버레이는 숨겨지며 IsTransitioning이 false가 된다
        [UnityTest]
        public IEnumerator RunAsync_StepFails_HidesOverlayAndRethrows() => UniTask.ToCoroutine(async () =>
        {
            controller.SetOverlay(overlay);
            sceneLoader.failScene = EScene.RunScene;
            bool thrown = false;
            try
            {
                await controller.NewTransition().WithOverlay().LoadScene(EScene.RunScene).RunAsync();
            }
            catch (InvalidOperationException)
            {
                thrown = true;
            }

            Assert.IsTrue(thrown);
            Assert.AreEqual("overlay.hide", log[log.Count - 1]);
            Assert.IsFalse(controller.IsTransitioning);
        });

        // 오버레이가 등록되지 않았는데 오버레이 트랜지션을 실행하면 아무것도 하지 않고 예외를 던진다
        [UnityTest]
        public IEnumerator RunAsync_OverlayRequestedButNotSet_Throws() => UniTask.ToCoroutine(async () =>
        {
            bool thrown = false;
            try
            {
                await controller.NewTransition().WithOverlay().LoadScene(EScene.Title).RunAsync();
            }
            catch (InvalidOperationException)
            {
                thrown = true;
            }

            Assert.IsTrue(thrown);
            Assert.IsEmpty(log);
            Assert.IsFalse(controller.IsTransitioning);
        });

        // NewTransition에서 같은 단계를 여러 번 부르면 순서대로 누적되어 실행된다
        [UnityTest]
        public IEnumerator NewTransition_RepeatedCalls_Accumulate() => UniTask.ToCoroutine(async () =>
        {
            await controller.NewTransition()
                .LoadResources("Cottage")
                .LoadResources("Common")
                .LoadScene(EScene.RunScene)
                .LoadScene(EScene.Title)
                .RunAsync();

            CollectionAssert.AreEqual(new[]
            {
                "resource.load:Cottage",
                "resource.load:Common",
                "scene.load:RunScene",
                "scene.load:Title",
                "scene.active:Title",
            }, log);
        });

        // 아무 단계도 없는 트랜지션은 아무것도 하지 않고 끝난다
        [UnityTest]
        public IEnumerator NewTransition_Empty_DoesNothing() => UniTask.ToCoroutine(async () =>
        {
            await controller.NewTransition().RunAsync();

            Assert.IsEmpty(log);
            Assert.IsFalse(controller.IsTransitioning);
        });

        // NewTransition은 매번 독립된 빌더를 주므로 다른 빌더의 단계가 섞이지 않는다
        [UnityTest]
        public IEnumerator NewTransition_ReturnsIndependentBuilders() => UniTask.ToCoroutine(async () =>
        {
            controller.NewTransition().LoadScene(EScene.Title).WithOverlay();

            await controller.NewTransition().LoadScene(EScene.RunScene).RunAsync();

            CollectionAssert.AreEqual(new[] { "scene.load:RunScene", "scene.active:RunScene" }, log);
        });

        // 리소스 라벨이 null이거나 비어 있으면 ArgumentException을 던진다
        [TestCase(null)]
        [TestCase("")]
        [TestCase("  ")]
        public void NewTransition_NullOrEmptyLabel_Throws(string label)
        {
            Assert.Throws<ArgumentException>(() => controller.NewTransition().LoadResources(label));
            Assert.Throws<ArgumentException>(() => controller.NewTransition().ReleaseResources(label));
        }

        // 씬에 None을 넘기면 ArgumentException을 던진다
        [Test]
        public void NewTransition_SceneNone_Throws()
        {
            Assert.Throws<ArgumentException>(() => controller.NewTransition().LoadScene(EScene.None));
            Assert.Throws<ArgumentException>(() => controller.NewTransition().UnloadScene(EScene.None));
        }

        // 테스트용 가짜 씬 로더, failScene으로 지정한 씬은 로드에 실패한다
        private class FakeSceneLoader : ISceneLoader
        {
            public UniTaskCompletionSource pending;
            public EScene activeScene;
            public EScene failScene;
            private readonly List<string> log;

            public FakeSceneLoader(List<string> log)
            {
                this.log = log;
            }

            public async UniTask LoadAdditiveAsync(EScene scene)
            {
                if (pending != null)
                {
                    await pending.Task;
                }
                if (scene == failScene)
                {
                    throw new InvalidOperationException("Broken scene");
                }
                log.Add("scene.load:" + scene);
            }

            public UniTask UnloadAsync(EScene scene)
            {
                log.Add("scene.unload:" + scene);
                return UniTask.CompletedTask;
            }

            public void SetActive(EScene scene)
            {
                activeScene = scene;
                log.Add("scene.active:" + scene);
            }

            public UniTask UnloadUnusedAsync()
            {
                log.Add("asset.unloadUnused");
                return UniTask.CompletedTask;
            }
        }

        // 테스트용 가짜 오버레이
        private class FakeOverlay : ITransitionOverlay
        {
            private readonly List<string> log;

            public FakeOverlay(List<string> log)
            {
                this.log = log;
            }

            public UniTask ShowAsync()
            {
                log.Add("overlay.show");
                return UniTask.CompletedTask;
            }

            public UniTask HideAsync()
            {
                log.Add("overlay.hide");
                return UniTask.CompletedTask;
            }
        }

        // 테스트용 가짜 리소스 로더, 모든 라벨에 텍스처 하나를 돌려준다
        private class FakeResourceLoader : IResourceLoader
        {
            private readonly List<string> log;
            private readonly Object asset;

            public FakeResourceLoader(List<string> log, Object asset)
            {
                this.log = log;
                this.asset = asset;
            }

            public UniTask<IReadOnlyList<(string address, Object asset)>> LoadAsync(string label)
            {
                log.Add("resource.load:" + label);
                IReadOnlyList<(string address, Object asset)> result = new List<(string address, Object asset)> { (label, asset) };
                return UniTask.FromResult(result);
            }

            public void Release(string label)
            {
                log.Add("resource.release:" + label);
            }
        }
    }
}
