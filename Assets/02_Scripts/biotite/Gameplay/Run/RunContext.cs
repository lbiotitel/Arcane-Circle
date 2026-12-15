using System.Collections.Generic;
using Currencies;
using Items;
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
        public EFaction Faction { get; set; }   // 계약한 종족
        public IReadOnlyList<FactionData> Factions { get; set; }   // 종족 전체, 종족의 이동 요새를 찾는다
        public int Day { get; set; }             // 이번 판 몇째 날 (상단 대결을 준비할 때마다 오른다)
        public int Wins { get; set; }            // 이번 판에 부순 적 마차 수

        public RunMapData Map { get; set; }      // 적 예산·보상 곡선

        public RunDeck Deck { get; set; }
        public RegionRoute Route { get; set; }
        public WagonLayout Layout { get; set; }
        public BattleRun Run { get; set; }      // 뺏은 화물 더미와 판 동안 들고 다니는 가방
        public CurrencyContainer Wallet { get; set; }
        public double StartEssence { get; set; }   // 판을 시작할 때의 정수, 정산에서 얻은 양을 구한다
        public MorningShop Shop { get; set; }

        public Wagon WagonEntity { get; set; }   // 플레이어 마차 (체력·스탯)
        public float WalkSpeedScale { get; set; }   // 이동 속도 스탯에 곱할 배율
        public RunnerDuel Duel { get; set; }     // 마차 대결 (적 마차와 두 진영)
        public EnemyWagonBuilder EnemyBuilder { get; set; }
        public RunnerTreadmill Treadmill { get; set; }
        public RunnerScenery Scenery { get; set; }
        public RunnerWagon Wagon { get; set; }
        public RunCamera Camera { get; set; }    // 준비·대결 시점으로 바꾼다

        public RunnerHUD HUD { get; set; }
        public RunnerPrepPanel PrepPanel { get; set; }
        public RunScreenLayout ScreenLayout { get; set; }   // 준비·대결 중엔 옆 패널을 빼고 화면을 넓힌다
        public DuelResultUI ResultUI { get; set; }   // 준비 화면의 지난 대결 준 피해
        public PartCardUI CardUI { get; set; }
        public BackpackUI BackpackUI { get; set; }
        public MorningShopUI ShopUI { get; set; }

        private readonly System.Random random = new System.Random();
        private readonly List<(LootData loot, int count)> rolled = new List<(LootData loot, int count)>();

        /// <summary>이동 속도 스탯에 배율을 곱한 달리는 속도를 구한다.</summary>
        /// <returns>달리는 속도 (m/초)</returns>
        public float WalkSpeed()
        {
            return (float)WagonEntity.Stats.GetValue(EStatType.MoveSpeed) * WalkSpeedScale;
        }

        /// <summary>그 종족이 타는 이동 요새를 찾는다.</summary>
        /// <param name="faction">종족</param>
        /// <returns>이동 요새, 없으면 null (바퀴 마차)</returns>
        public FortressData FortressOf(EFaction faction)
        {
            foreach (FactionData data in Factions) if (data.Faction == faction) return data.Fortress;
            return null;
        }

        /// <summary>가방 칸 수(짐칸으로 오르는 스탯)를 구한다.</summary>
        /// <returns>열린 칸 수</returns>
        public int BagSlots()
        {
            return (int)WagonEntity.Stats.GetValue(EStatType.BackpackSlots);
        }

        /// <summary>부순 적 종족의 화물 테이블을 그날 횟수만큼 굴려 화물 더미에 쌓는다.</summary>
        public void RollCargo()
        {
            for (int i = Map.CargoRolls(Day); i > 0; i--)
            {
                Route.Enemy.Cargo.Roll(random, rolled);
                foreach ((LootData loot, int count) in rolled) Run.RoomLoot.Add(loot, count);
            }
        }

        /// <summary>지금 지역의 테마를 적용한다.</summary>
        /// <param name="instant">배경을 모두 바로 바꿀지 (판 시작), 아니면 앞으로 오는 조각부터</param>
        public void EnterRegion(bool instant)
        {
            Scenery.SetTheme(Route.Current.Theme, instant);
        }

        /// <summary>마차와 두 진영의 싸움을 멈춘다.</summary>
        public void StopWorld()
        {
            Treadmill.Speed = 0f;
            Duel.SetFighting(false);
        }
    }
}
