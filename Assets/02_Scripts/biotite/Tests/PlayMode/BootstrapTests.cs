using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// Bootstrap 씬 경유 흐름 검증
public class BootstrapTests
{
    private const float TIMEOUT_SECONDS = 5f;

    [TearDown]
    public void TearDown()
    {
        foreach (Managers managers in Object.FindObjectsByType<Managers>(FindObjectsSortMode.None))
        {
            Object.DestroyImmediate(managers.gameObject);
        }
    }

    // Bootstrap 씬을 로드하면 Title이 additive로 쌓여 활성 씬이 되고 Bootstrap과 Managers는 그대로 남는다
    [UnityTest]
    public IEnumerator LoadBootstrap_StacksTitleAdditively()
    {
        SceneManager.LoadScene("Bootstrap");

        float elapsed = 0f;
        while (SceneManager.GetActiveScene().name != "Title" && elapsed < TIMEOUT_SECONDS)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        Assert.AreEqual("Title", SceneManager.GetActiveScene().name);
        Assert.IsTrue(SceneManager.GetSceneByName("Bootstrap").isLoaded);
        Assert.AreEqual("Bootstrap", Object.FindFirstObjectByType<Managers>().gameObject.scene.name);
        Assert.IsNotNull(Managers.Scene);
    }
}
