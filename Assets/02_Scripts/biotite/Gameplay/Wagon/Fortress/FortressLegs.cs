using System.Collections.Generic;
using UnityEngine;

namespace WagonSystem
{
    // 이동 요새의 다리: 간 거리로 발을 번갈아 딛게 하고 무릎 각도를 계산한다
    public class FortressLegs : FortressDrive
    {
        // 다리 하나의 부위와 걸음 상태
        private class Leg
        {
            public Transform Hip;
            public Transform Gear;   // 톱니가 없는 종족이면 null
            public Transform Thigh;
            public Transform Shin;
            public Transform Foot;
            public ParticleSystem Dust;
            public float Side;          // 왼쪽 -1, 오른쪽 1
            public Vector3 Home;        // 서 있을 때 발바닥 자리 (마차 로컬)
            public float PhaseOffset;   // 함께 딛는 발끼리 같은 걸음 시작점
            public bool IsPlanted = true;
        }

        private const float LAND_LEAD = 0.1f;        // 몸통이 가장 낮아지기 전에 발이 먼저 닿는 만큼 (주기 비율)
        private const float SETTLE_TIME = 0.25f;     // 걷기 시작하거나 멈춰 설 때 걸음이 바뀌는 시간 (초)
        private const float DUST_WEIGHT = 0.5f;      // 걸음이 이만큼 커진 뒤부터 흙먼지를 낸다
        private const float MIDDLE_OUT = 0.35f;      // 가운데 다리가 맨 앞뒤 다리보다 더 벌어지는 거리 (m)
        private const float GEAR_IDLE_SPEED = 40f;   // 서 있을 때 톱니가 도는 속도 (도/초)
        private const float GEAR_WALK_SPIN = 60f;    // 1m 갈 때 톱니가 더 도는 각도 (도)

        private readonly List<Leg> legs = new List<Leg>();
        private float posedTravel = -1f;   // 직전 자세를 잡을 때까지 간 거리 (m), 음수면 아직 없음
        private float weight;              // 걸음 크기 (0이면 서 있음, 1이면 걷는 중)

        /// <summary>어깨에 다리 부위를 만들고 선 자리와 딛는 순서를 정한다.</summary>
        /// <param name="shoulder">어깨 가운데</param>
        /// <param name="side">왼쪽 -1, 오른쪽 1</param>
        /// <param name="along">앞뒤 자리 (맨 앞 1, 맨 뒤 -1)</param>
        /// <param name="pair">앞에서부터 쌍 번호</param>
        protected override void AddLimb(Transform shoulder, float side, float along, int pair)
        {
            bool isFirst = side > 0f == (Data.IsSameSideStep || pair % 2 == 0);
            Leg leg = new Leg { Hip = shoulder, Side = side, PhaseOffset = isFirst ? 0f : 0.5f };
            float outward = Data.FootOut + MIDDLE_OUT * (1f - Mathf.Abs(along));
            leg.Home = new Vector3(shoulder.localPosition.x + side * outward, 0f, shoulder.localPosition.z + along * Data.FootSpread);
            leg.Thigh = Instantiate(Data.ThighModel, transform).transform;
            leg.Shin = Instantiate(Data.ShinModel, transform).transform;
            leg.Foot = Instantiate(Data.FootModel, transform).transform;
            if (Data.DustPrefab != null) leg.Dust = Instantiate(Data.DustPrefab, leg.Foot);
            if (Data.GearModel != null)
            {
                leg.Gear = Instantiate(Data.GearModel, shoulder).transform;
                leg.Gear.localPosition = Vector3.right * (side * FortressData.BoundsOf(Data.ShoulderModel).extents.x);
                leg.Gear.localRotation = Quaternion.Euler(0f, 0f, -90f * side);
            }
            legs.Add(leg);
        }

        /// <summary>걷는 중인지에 맞춰 걸음 크기를 바꾸고, 톱니를 돌리고 발 자리를 정해 다리를 잇는다.</summary>
        /// <param name="deltaTime">프레임 시간 (초)</param>
        protected override void Pose(float deltaTime)
        {
            float step = posedTravel < 0f ? 0f : Traveled - posedTravel;
            posedTravel = Traveled;
            weight = Mathf.MoveTowards(weight, step > 0f ? 1f : 0f, deltaTime / SETTLE_TIME);
            foreach (Leg leg in legs)
            {
                if (leg.Gear != null) leg.Gear.Rotate(Vector3.up, GEAR_IDLE_SPEED * deltaTime + step * GEAR_WALK_SPIN, Space.Self);
                float phase = Mathf.Repeat(Traveled / Data.CycleLength + LAND_LEAD + leg.PhaseOffset, 1f);
                bool isPlanted = phase < Data.Stance;
                if (isPlanted && !leg.IsPlanted && weight >= DUST_WEIGHT && leg.Dust != null) leg.Dust.Play();
                leg.IsPlanted = isPlanted;
                leg.Foot.SetPositionAndRotation(Wagon.TransformPoint(leg.Home + StepOffset(phase) * weight), Wagon.rotation);
                Bend(leg);
            }
        }

        /// <summary>걸음 위치에서 발이 제자리에서 얼마나 떨어져 있는지 구한다 (딛는 동안은 길과 같은 속도로 밀린다).</summary>
        /// <param name="phase">걸음 위치 (0~1, 0이 발이 닿는 순간)</param>
        /// <returns>제자리 기준 앞뒤·높이 (m)</returns>
        private Vector3 StepOffset(float phase)
        {
            if (phase < Data.Stance) return Vector3.forward * (Data.Stride * (0.5f - phase / Data.Stance));
            float swing = (phase - Data.Stance) / (1f - Data.Stance);
            return new Vector3(0f, Mathf.Sin(swing * Mathf.PI) * Data.FootLift, Data.Stride * (Mathf.SmoothStep(0f, 1f, swing) - 0.5f));
        }

        /// <summary>엉덩이와 발목 사이를 허벅지·정강이 두 마디로 잇고 무릎을 정한 쪽으로 굽힌다.</summary>
        /// <param name="leg">다리</param>
        private void Bend(Leg leg)
        {
            float thigh = FortressData.HeightOf(Data.ThighModel);
            float shin = FortressData.HeightOf(Data.ShinModel);
            Vector3 hip = leg.Hip.position;
            Vector3 toAnkle = leg.Foot.position + Wagon.up * FortressData.HeightOf(Data.FootModel) - hip;
            float reach = Mathf.Clamp(toAnkle.magnitude, Mathf.Abs(shin - thigh) + 0.001f, thigh + shin - 0.001f);
            Vector3 direction = toAnkle.normalized;
            float along = (thigh * thigh - shin * shin + reach * reach) / (2f * reach);
            float bend = Mathf.Sqrt(Mathf.Max(0f, thigh * thigh - along * along));
            Vector3 kneeSide = Wagon.rotation * Vector3.Scale(Data.KneeDirection, new Vector3(leg.Side, 1f, 1f));
            Vector3 knee = hip + direction * along + Vector3.ProjectOnPlane(kneeSide, direction).normalized * bend;
            PlaceBone(leg.Thigh, hip, knee);
            PlaceBone(leg.Shin, knee, hip + direction * reach);
        }

        /// <summary>마디를 시작 점에 놓고 y축이 끝 점을 향하게 돌린다.</summary>
        /// <param name="bone">마디</param>
        /// <param name="from">시작 관절 (월드)</param>
        /// <param name="to">끝 관절 (월드)</param>
        private void PlaceBone(Transform bone, Vector3 from, Vector3 to)
        {
            Vector3 up = to - from;
            bone.SetPositionAndRotation(from, Quaternion.LookRotation(Vector3.ProjectOnPlane(Wagon.forward, up), up));
        }
    }
}
