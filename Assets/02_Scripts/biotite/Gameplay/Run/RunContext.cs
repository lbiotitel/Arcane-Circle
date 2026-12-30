using System.Collections.Generic;
using Currencies;
using StateMachineSystem;
using UISystem;
using CastleSystem;

namespace RunSystem
{
    // 판 진행 상태들이 함께 쓰는 판 데이터·월드·창 묶음, RunnerController가 채운다
    public class RunContext
    {
        public StateMachine Machine { get; set; }
        public EFaction Faction { get; set; }   // 고른 종족
        public string PlayerName { get; set; } = "플레이어";   // 로그인이 생기면 계정 이름
        public IReadOnlyList<FactionData> Factions { get; set; }   // 종족 전체, 종족의 땅과 패시브를 찾는다
        public RunRecord Record { get; } = new RunRecord();   // 판 수·하트·트로피
        public EDuelOutcome Outcome { get; set; }   // 방금 끝난 대결의 결과
        public bool Won => Outcome == EDuelOutcome.Win;
        public double PartGold { get; set; }     // 방금 끝난 대결 뒤 기물(짐칸 등)이 주는 골드, 다음 준비 때 받는다

        public RunMapData Map { get; set; }      // 골드·보상 곡선

        public RunDeck Deck { get; set; }
        public CastleLayout Layout { get; set; }
        public CurrencyContainer Wallet { get; set; }
        public RunShop Shop { get; set; }

        public Castle Castle { get; set; }   // 플레이어 성 (체력·스탯)
        public DuelController Duel { get; set; }     // 성 대결 (적 성과 두 진영)
        public RunSaving.RunSaver Saver { get; set; }   // 판이 바뀔 때마다 저장한다
        public PvpMatcher Matcher { get; set; }   // 서버에서 상대를 찾고, 못 찾으면 저장된 배치에서 찾는다
        public IReadOnlyList<PieceData> Pieces { get; set; }   // 공용·종족 기물 전체
        public CastleData CastleData { get; set; }   // 성 초기 스탯·격자 규격
        public RunnerScenery Scenery { get; set; }
        public CastleController CastleController { get; set; }
        public RunCamera Camera { get; set; }    // 준비·대결 시점으로 바꾼다

        public RunnerPrepPanel PrepPanel { get; set; }
        public DuelResultUI ResultUI { get; set; }   // 준비 화면의 지난 대결 준 피해
        public RunShopUI ShopUI { get; set; }       // 준비 화면 상점
        public PlayerHUD PlayerHUD { get; set; }         // 대결 중 속도 버튼·시계 묶음과 재화
        public CastleInfoUI InfoUI { get; set; }       // 준비 화면 왼쪽 위 성 정보와 판 성적
        public DuelSpeedUI SpeedUI { get; set; }       // 대결 중 배속 버튼
        public DuelClockUI ClockUI { get; set; }       // 대결 중 싸운 시간
        public DuelLogUI LogUI { get; set; }           // 대결 중 발동한 우리 기물
        public DuelOutcomeUI OutcomeUI { get; set; }   // 대결 결과·정산 창


        /// <summary>종족 데이터(땅·특성)를 찾는다.</summary>
        /// <param name="faction">종족</param>
        /// <returns>종족 데이터, 없으면 null</returns>
        public FactionData FactionOf(EFaction faction)
        {
            foreach (FactionData data in Factions) if (data.Faction == faction) return data;
            return null;
        }
    }
}
