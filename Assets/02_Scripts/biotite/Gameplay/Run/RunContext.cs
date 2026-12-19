using System.Collections.Generic;
using Currencies;
using StateMachineSystem;
using Stats;
using UISystem;
using WagonSystem;

namespace RunSystem
{
    // 판 진행 상태들이 함께 쓰는 판 데이터·월드·창 묶음, RunnerController가 채운다
    public class RunContext
    {
        public StateMachine Machine { get; set; }
        public EFaction Faction { get; set; }   // 고른 종족
        public string PlayerName { get; set; } = "플레이어";   // 로그인이 생기면 계정 이름
        public IReadOnlyList<FactionData> Factions { get; set; }   // 종족 전체, 종족의 이동 요새와 패시브를 찾는다
        public RunRecord Record { get; } = new RunRecord();   // 판 수·하트·트로피
        public bool Won { get; set; }            // 방금 끝난 대결을 이겼는지
        public double PartGold { get; set; }     // 방금 끝난 대결 뒤 기물(짐칸 등)이 주는 골드, 다음 준비 때 받는다

        public RunMapData Map { get; set; }      // 골드·보상 곡선, 종족마다의 땅

        public RunDeck Deck { get; set; }
        public WagonLayout Layout { get; set; }
        public CurrencyContainer Wallet { get; set; }
        public RunShop Shop { get; set; }

        public Wagon WagonEntity { get; set; }   // 플레이어 마차 (체력·스탯)
        public float WalkSpeedScale { get; set; }   // 이동 속도 스탯에 곱할 배율
        public RunnerDuel Duel { get; set; }     // 마차 대결 (적 마차와 두 진영)
        public PvpMatcher Matcher { get; set; }   // 서버에서 상대를 찾고, 못 찾으면 저장된 배치에서 찾는다
        public IReadOnlyList<WagonPartData> Pieces { get; set; }   // 공용·종족 기물 전체
        public WagonData WagonData { get; set; }   // 마차 초기 스탯·격자 규격
        public RunnerTreadmill Treadmill { get; set; }
        public RunnerScenery Scenery { get; set; }
        public RunnerWagon Wagon { get; set; }
        public RunCamera Camera { get; set; }    // 준비·대결 시점으로 바꾼다

        public RunnerPrepPanel PrepPanel { get; set; }
        public DuelResultUI ResultUI { get; set; }   // 준비 화면의 지난 대결 준 피해
        public RunShopUI ShopUI { get; set; }       // 준비 화면 상점
        public PlayerHUD PlayerHUD { get; set; }         // 대결 중 우리 체력·행동력 막대
        public FortressInfoUI InfoUI { get; set; }       // 준비 화면 왼쪽 위 요새 정보
        public RunRecordUI RecordUI { get; set; }   // 준비 화면 오른쪽 위 라운드·승리·생명
        public DuelSpeedUI SpeedUI { get; set; }       // 대결 중 배속 버튼
        public DuelClockUI ClockUI { get; set; }       // 대결 중 싸운 시간
        public DuelLogUI LogUI { get; set; }           // 대결 중 발동한 우리 기물
        public EnemyHudUI EnemyHud { get; set; }       // 대결 중 적 마차 체력·행동력
        public DuelOutcomeUI OutcomeUI { get; set; }   // 대결 결과·정산 창
        public MatchmakingUI MatchUI { get; set; }     // 매칭 기다림·매칭 완료 창


        /// <summary>이동 속도 스탯에 배율을 곱한 달리는 속도를 구한다.</summary>
        /// <returns>달리는 속도 (m/초)</returns>
        public float WalkSpeed()
        {
            return (float)WagonEntity.Stats.GetValue(EStatType.MoveSpeed) * WalkSpeedScale;
        }

        /// <summary>종족 데이터(이동 요새·패시브)를 찾는다.</summary>
        /// <param name="faction">종족</param>
        /// <returns>종족 데이터, 없으면 null</returns>
        public FactionData FactionOf(EFaction faction)
        {
            foreach (FactionData data in Factions) if (data.Faction == faction) return data;
            return null;
        }
    }
}
