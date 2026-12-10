using Relics;
using UnityEngine;

// hoon 시스템 전역 루트, Managers처럼 순수 클래스를 합성한다 (VContainer 도입 시 LifetimeScope 등록으로 바뀔 수 있음)
public static class HoonManagers
{
    private const string RELIC_DATABASE_ADDRESS = "Data/RelicDatabase";

    private static RelicCollection relics;
    private static RelicGranter relicGranter;

    public static RelicCollection Relics   // 데이터 라벨 로드 후에 접근한다
    {
        get
        {
            if (relics == null)
            {
                CreateRelics();
            }
            return relics;
        }
    }

    /// <summary>플레이 시작마다 이전 세션의 정적 상태를 비운다.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        relicGranter = null;
        relics = null;
    }

    /// <summary>유물 데이터베이스로 컬렉션과 이벤트형 지급기를 만든다.</summary>
    private static void CreateRelics()
    {
        RelicDatabase database = Managers.Resource.Get<RelicDatabase>(RELIC_DATABASE_ADDRESS);
        relics = new RelicCollection(database.Relics);
        relicGranter = new RelicGranter(relics, Managers.Event);
    }
}
