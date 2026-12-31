using System.Collections.Generic;
using DG.Tweening;
using Stats;
using UnityEngine;

namespace CastleSystem
{
    // 막사 기물 하나, 대결을 시작할 때 부대를 내보내고 싸우는 동안 지원군을 보내며 병사에게 줄 보너스를 모은다
    public class Barracks : IPartAction
    {
        private const float SPAWN_PUNCH = 0.15f;      // 병사가 나올 때 막사가 들썩이는 비율
        private const float SPAWN_DURATION = 0.3f;    // 들썩이는 시간 (초)

        private readonly PartBody body;        // 막사의 몸
        private readonly PlacedPart part;
        private readonly Transform building;   // 막사 기물 루트
        private readonly UnitArmy army;      // 병사를 만들고 치우는 부대
        private readonly Castle castle;          // 이 막사가 놓인 성
        private readonly TriggerEventQueue triggerEventQueue;    // 부대를 부른 것을 알릴 사건 줄

        public StatContainer UnitBonusStats { get; } = new StatContainer();   // 이 막사의 병사에게 줄 보너스, 값은 쓰지 않고 모디파이어만 담는다
        private readonly object bonusSource = new object();
        private readonly List<StatModifier> bonusBuffer = new List<StatModifier>();

        private const float REINFORCE_SHARE = 0.5f;   // 지원군 한 번이 채우는 빈자리의 비율
        private bool isActive;           // 싸우는 중인지
        private float waited;            // 지난 지원군 뒤로 지난 시간 (초)
        private float reinforcements;    // 아직 내보내지 않은 지원군 수, 한 명이 안 되면 다음으로 넘긴다

        #region 준비와 정리

        /// <summary>막사의 몸과 실린 성을 받는다.</summary>
        /// <param name="body">막사의 몸</param>
        /// <param name="owner">병사 부대를 가진 성</param>
        public Barracks(PartBody body, CastleController owner)
        {
            this.body = body;
            part = body.Part;
            building = body.transform;
            army = owner.Army;
            castle = owner.Castle;
            triggerEventQueue = owner.TriggerEventQueue;
        }

        /// <summary>싸우는 동안만 지원군을 보내고, 바뀔 때마다 간격을 처음부터 잰다.</summary>
        /// <param name="isOn">싸우는 중인지</param>
        public void SetActive(bool isOn)
        {
            isActive = isOn;
            waited = 0f;
            reinforcements = 0f;
        }

        /// <summary>나간 병사는 성이 부대째 치워 할 일이 없다.</summary>
        public void Cancel()
        {
        }

        /// <summary>정리할 것이 없다.</summary>
        public void Dispose()
        {
        }

        #endregion

        #region 스탯

        /// <summary>막사에 쌓인 강화와 다른 기물의 패시브에서 병사에게 줄 보너스를 다시 모은다.</summary>
        public void RefreshStats()
        {
            bonusBuffer.Clear();
            body.EffectAccount.AppendUnitStats(bonusBuffer);
            UnitBonusStats.RemoveModifier(bonusSource);
            foreach (StatModifier bonus in bonusBuffer)
            {
                if (!UnitBonusStats.Contains(bonus.Type)) UnitBonusStats.AddStat(new ModifierStat(bonus.Type, 0d));
                UnitBonusStats.AddModifier(bonus, bonusSource);
            }
        }

        /// <summary>내보낼 병사의 스탯을 구한다.</summary>
        /// <returns>병사 하나의 스탯</returns>
        public StatContainer GetCombatStats()
        {
            RefreshStats();
            return army.PreviewStats(part, UnitBonusStats);
        }

        #endregion

        #region 부대 부르기

        /// <summary>막사를 들썩이며 부대 전체를 성의 줄에 세운다 (대결마다 한 번).</summary>
        public void Muster()
        {
            BarracksPieceData piece = body.EffectAccount.UnitPiece;
            army.AddSquad(part, piece.UnitData, UnitBonusStats, CountSquad(piece, body.EffectAccount));
            PlaySpawn();
            triggerEventQueue.Enqueue(new TriggerEvent(ETrigger.SquadOut, castle.Side, part, building.position));
        }

        /// <summary>이 막사의 병사 모두가 기다리지 않고 더 때리게 한다.</summary>
        /// <param name="count">더 때릴 횟수</param>
        /// <param name="multiplier">그 공격의 피해 배율</param>
        /// <param name="wait">늦출 시간, 병사는 저마다 닿을 때 때려 쓰지 않는다</param>
        public void Activate(int count, double multiplier, float wait)
        {
            foreach (Unit unit in army.Alive)
            {
                if (unit == null || unit.IsDead || unit.Part != part) continue;
                for (int i = 0; i < count; i++) unit.AddStrike(multiplier);
            }
        }

        /// <summary>효과를 더한 병사 수를 센다.</summary>
        /// <param name="piece">막사 기물</param>
        /// <param name="account">막사의 효과 통장</param>
        /// <returns>내보낼 병사 수 (1 이상)</returns>
        public static int CountSquad(BarracksPieceData piece, EffectAccount account)
        {
            double count = piece.SquadSize + account.Get(EStatType.SquadSize);
            return Mathf.Max(1, Mathf.RoundToInt((float)(count * (1d + account.Get(EStatType.SquadRate)))));
        }

        /// <summary>지원군이 나오는 간격을 구한다 (받은 속도까지 반영한다).</summary>
        /// <param name="piece">막사 기물</param>
        /// <param name="account">막사의 효과 통장</param>
        /// <returns>간격 (초), 0이면 지원 없음</returns>
        public static float GetReinforceGap(BarracksPieceData piece, EffectAccount account)
        {
            return piece.ReinforceGap / (float)account.Speed;
        }

        /// <summary>빈자리의 절반을 세고, 한 명이 안 되는 몫은 다음으로 넘긴다 (빈자리가 없으면 넘긴 몫도 버린다).</summary>
        /// <param name="vacancy">빈자리 수</param>
        /// <param name="carried">넘겨 둔 몫</param>
        /// <returns>내보낼 인원</returns>
        public static int CountReinforcement(int vacancy, ref float carried)
        {
            carried = vacancy == 0 ? 0f : carried + vacancy * REINFORCE_SHARE;
            int count = Mathf.FloorToInt(carried);
            carried -= count;
            return count;
        }

        /// <summary>싸우는 동안 막사 속도로 간격을 재고, 다 차면 지원군을 보낸다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        public void Tick(float deltaTime)
        {
            BarracksPieceData piece = body.EffectAccount.UnitPiece;
            if (!isActive || piece.ReinforceGap <= 0f) return;
            waited += deltaTime * (float)body.Speed;
            if (waited < piece.ReinforceGap) return;
            waited -= piece.ReinforceGap;
            Reinforce(piece, CountReinforcement(CountVacancy(piece), ref reinforcements));
        }

        /// <summary>간격을 기다리지 않고 빈자리를 바로 모두 채운다.</summary>
        public void SendReinforcements()
        {
            BarracksPieceData piece = body.EffectAccount.UnitPiece;
            if (isActive && piece.ReinforceGap > 0f) Reinforce(piece, CountVacancy(piece));
        }

        /// <summary>지원군으로 채울 수 있는 자리를 센다.</summary>
        /// <param name="piece">막사 기물</param>
        /// <returns>빈자리 수</returns>
        private int CountVacancy(BarracksPieceData piece)
        {
            return army.CountVacancy(part, CountSquad(piece, body.EffectAccount));
        }

        /// <summary>지원군을 성문으로 내보낸다.</summary>
        /// <param name="piece">막사 기물</param>
        /// <param name="count">인원</param>
        private void Reinforce(BarracksPieceData piece, int count)
        {
            if (count == 0) return;
            army.Reinforce(part, piece.UnitData, UnitBonusStats, count);
            PlaySpawn();
        }

        /// <summary>병사가 나올 때 막사를 들썩인다.</summary>
        private void PlaySpawn()
        {
            building.DOKill(true);
            building.DOPunchScale(Vector3.one * SPAWN_PUNCH, SPAWN_DURATION, 6, 0.6f).SetLink(building.gameObject);
        }

        #endregion
    }
}
