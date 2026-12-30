using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using RunSystem;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;
using Random = UnityEngine.Random;

namespace OnlineSystem
{
    // 방 목록에 보일 방 하나
    public class RoomInfo
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string HostName { get; set; }
        public EFaction HostFaction { get; set; }
        public int PeopleCount { get; set; }
        public int Capacity { get; set; }
    }

    // 방장이 바뀔 때 서비스에 맡길 것이 없다는 표시, 이어갈 내용은 참가자들이 이미 가지고 있다 (넣지 않으면 서비스가 방장을 넘기지 않는다)
    public class EmptyMigrationData : IMigrationDataHandler
    {
        /// <summary>맡길 내용을 준다.</summary>
        /// <returns>빈 내용</returns>
        public byte[] Generate()
        {
            return Array.Empty<byte>();
        }

        /// <summary>맡긴 내용이 없어 아무것도 하지 않는다.</summary>
        /// <param name="migrationData">받은 내용</param>
        public void Apply(byte[] migrationData)
        {
        }
    }

    // Unity 멀티플레이 서비스 입구: 로그인하고 방을 만들고 찾고 들어간다 (메시지 전달은 OnlineRoom이 한다)
    public class RoomService
    {
        private const string SESSION_TYPE = "GreatWar";
        private const string VERSION_KEY = "version";
        private const string HOST_NAME_KEY = "hostName";
        private const string HOST_FACTION_KEY = "hostFaction";
        private const string PROFILE_ARGUMENT = "-onlineProfile";   // 한 PC에서 여러 명으로 시험할 때 주는 실행 인자
        private const float MIN_SEARCH = 2f;   // 빠른 시작이 열린 방을 찾는 시간 (초), 동시에 눌러 방이 갈리지 않게 사람마다 다르게 한다
        private const float MAX_SEARCH = 6f;
        private const int LIST_COUNT = 20;     // 목록에 받을 방 수
        private static readonly TimeSpan MigrationUploadGap = TimeSpan.FromDays(1);       // 맡길 내용이 없어 사실상 올리지 않는다
        private static readonly TimeSpan MigrationTimeout = TimeSpan.FromSeconds(3);

        /// <summary>방을 새로 만든다.</summary>
        /// <param name="host">방장 소개</param>
        /// <param name="capacity">방 인원</param>
        /// <returns>만든 방</returns>
        public async UniTask<ISession> CreateAsync(RoomGuest host, int capacity)
        {
            await SignInAsync();
            return await MultiplayerService.Instance.CreateSessionAsync(CreateOptions(host, capacity));
        }

        /// <summary>열린 방에 들어가고, 없으면 새로 만든다.</summary>
        /// <param name="host">방을 만들 때 쓸 내 소개</param>
        /// <param name="capacity">방 인원</param>
        /// <returns>들어간 방</returns>
        public async UniTask<ISession> QuickAsync(RoomGuest host, int capacity)
        {
            await SignInAsync();
            QuickJoinOptions search = new QuickJoinOptions { CreateSession = true, Timeout = TimeSpan.FromSeconds(Random.Range(MIN_SEARCH, MAX_SEARCH)) };
            search.Filters.Add(SameVersion());
            return await MultiplayerService.Instance.MatchmakeSessionAsync(search, CreateOptions(host, capacity));
        }

        /// <summary>목록에서 고른 방에 들어간다.</summary>
        /// <param name="id">방 id</param>
        /// <returns>들어간 방</returns>
        public async UniTask<ISession> JoinAsync(string id)
        {
            await SignInAsync();
            return await MultiplayerService.Instance.JoinSessionByIdAsync(id, new JoinSessionOptions { Type = SESSION_TYPE }.WithHostMigration(new EmptyMigrationData(), MigrationUploadGap, MigrationTimeout));
        }

        /// <summary>같은 버전의 들어갈 수 있는 방을 최근 것부터 받는다.</summary>
        /// <returns>방 목록</returns>
        public async UniTask<List<RoomInfo>> QueryAsync()
        {
            await SignInAsync();
            QuerySessionsOptions options = new QuerySessionsOptions { Count = LIST_COUNT };
            options.FilterOptions.Add(SameVersion());
            options.FilterOptions.Add(new FilterOption(FilterField.AvailableSlots, "0", FilterOperation.Greater));
            options.SortOptions.Add(new SortOption(SortOrder.Descending, SortField.CreationTime));
            QuerySessionsResults results = await MultiplayerService.Instance.QuerySessionsAsync(options);
            return results.Sessions.Where(session => !session.IsLocked).Select(ToInfo).ToList();
        }

        /// <summary>서비스를 켜고 익명으로 로그인한다 (이미 했으면 넘어간다).</summary>
        /// <returns>작업</returns>
        private static async UniTask SignInAsync()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                InitializationOptions options = new InitializationOptions();
                string[] arguments = Environment.GetCommandLineArgs();
                int index = Array.IndexOf(arguments, PROFILE_ARGUMENT);
                if (index >= 0 && index + 1 < arguments.Length) options.SetProfile(arguments[index + 1]);
                await UnityServices.InitializeAsync(options);
            }
            if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        /// <summary>릴레이로 잇고 목록에 방장 소개가 보이는 방 설정을 만든다.</summary>
        /// <param name="host">방장 소개</param>
        /// <param name="capacity">방 인원</param>
        /// <returns>방 설정</returns>
        private static SessionOptions CreateOptions(RoomGuest host, int capacity)
        {
            SessionOptions options = new SessionOptions { Type = SESSION_TYPE, Name = $"{host.name}의 방", MaxPlayers = capacity }
                .WithRelayNetwork()
                .WithHostMigration(new EmptyMigrationData(), MigrationUploadGap, MigrationTimeout);
            options.SessionProperties[VERSION_KEY] = new SessionProperty(Application.version, VisibilityPropertyOptions.Public, PropertyIndex.String1);
            options.SessionProperties[HOST_NAME_KEY] = new SessionProperty(host.name);
            options.SessionProperties[HOST_FACTION_KEY] = new SessionProperty(host.faction.ToString());
            return options;
        }

        /// <summary>방 목록에 보일 방장 소개를 새 방장으로 바꾼다, 실패해도 게임은 계속한다.</summary>
        /// <param name="session">새 방장의 방</param>
        /// <param name="host">새 방장 소개</param>
        /// <returns>작업</returns>
        public static async UniTaskVoid SaveHostAsync(IHostSession session, RoomGuest host)
        {
            try
            {
                session.Name = $"{host.name}의 방";
                session.SetProperty(HOST_NAME_KEY, new SessionProperty(host.name));
                session.SetProperty(HOST_FACTION_KEY, new SessionProperty(host.faction.ToString()));
                await session.SavePropertiesAsync();
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Online] 새 방장을 방 목록에 적지 못했습니다: {exception.Message}");
            }
        }

        /// <summary>같은 버전의 방만 고르는 조건을 만든다.</summary>
        /// <returns>조건</returns>
        private static FilterOption SameVersion()
        {
            return new FilterOption(FilterField.StringIndex1, Application.version, FilterOperation.Equal);
        }

        /// <summary>서비스가 준 방을 목록용으로 바꾼다.</summary>
        /// <param name="session">서비스의 방</param>
        /// <returns>목록용 방</returns>
        private static RoomInfo ToInfo(ISessionInfo session)
        {
            Enum.TryParse(ReadProperty(session, HOST_FACTION_KEY), out EFaction faction);
            return new RoomInfo
            {
                Id = session.Id,
                Name = session.Name,
                HostName = ReadProperty(session, HOST_NAME_KEY),
                HostFaction = faction,
                PeopleCount = session.MaxPlayers - session.AvailableSlots,
                Capacity = session.MaxPlayers
            };
        }

        /// <summary>방에 적힌 값을 읽는다.</summary>
        /// <param name="session">서비스의 방</param>
        /// <param name="key">이름</param>
        /// <returns>값, 없으면 빈 글</returns>
        private static string ReadProperty(ISessionInfo session, string key)
        {
            return session.Properties != null && session.Properties.TryGetValue(key, out SessionProperty property) ? property.Value : string.Empty;
        }
    }
}
