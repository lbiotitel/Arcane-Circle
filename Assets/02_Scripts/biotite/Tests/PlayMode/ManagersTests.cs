using System;
using System.Collections;
using Currencies;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// Managers 싱글톤 생성·중복 처리·정리 규칙 검증
public class ManagersTests
{
    [TearDown]
    public void TearDown()
    {
        foreach (Managers managers in Object.FindObjectsByType<Managers>(FindObjectsSortMode.None))
        {
            Object.DestroyImmediate(managers.gameObject);
        }
    }

    // Managers를 만들면 Player(재화·스킬), Resource, Scene에 접근할 수 있다
    [Test]
    public void Create_ExposesSubsystems()
    {
        CreateManagers();

        Assert.IsNotNull(Managers.Player.Currency);
        Assert.IsNotNull(Managers.Player.Skills);
        Assert.IsNotNull(Managers.Resource);
        Assert.IsNotNull(Managers.Scene);
    }

    // Managers는 DontDestroyOnLoad로 옮겨지지 않고 생성된 씬에 그대로 있다
    [Test]
    public void Create_StaysInOwnScene()
    {
        GameObject managers = CreateManagers();

        Assert.AreEqual(SceneManager.GetActiveScene(), managers.scene);
    }

    // 두 번째 Managers는 스스로 파괴되고 기존 인스턴스와 컨테이너 상태가 유지된다
    [UnityTest]
    public IEnumerator CreateSecond_DestroysItselfAndKeepsFirst()
    {
        GameObject first = CreateManagers();
        CurrencyContainer currency = Managers.Player.Currency;
        currency.Add(ECurrencyType.Gold, 10d);

        GameObject second = CreateManagers();
        yield return null;

        Assert.IsTrue(second == null);
        Assert.IsTrue(first != null);
        Assert.AreSame(currency, Managers.Player.Currency);
        Assert.AreEqual(10d, Managers.Player.Currency.Get(ECurrencyType.Gold));
    }

    // Managers가 없을 때 접근하면 Bootstrap 씬 안내가 담긴 예외를 던진다
    [Test]
    public void Access_WithoutManagers_ThrowsBootstrapMessage()
    {
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => _ = Managers.Player.Currency);

        StringAssert.Contains("Bootstrap", exception.Message);
    }

    // Managers가 파괴되면 정적 접근이 다시 예외를 던진다
    [Test]
    public void Destroy_ClearsInstance()
    {
        GameObject managers = CreateManagers();

        Object.DestroyImmediate(managers);

        Assert.Throws<InvalidOperationException>(() => _ = Managers.Resource);
    }

    private static GameObject CreateManagers()
    {
        GameObject managers = new GameObject("Managers");
        managers.AddComponent<Managers>();
        return managers;
    }
}
