using System.Collections.Generic;
using UnityEngine;

namespace CastleSystem
{
    // 불타는 병사들의 불꽃: 한 부대가 파티클 하나를 함께 쓰고, 피해 배율이 클수록 크게 타며 병사를 따라 움직인다
    public class RageFlames : MonoBehaviour
    {
        [SerializeField] private ParticleSystem flame;

        private readonly Dictionary<uint, Vector3> positions = new Dictionary<uint, Vector3>();   // 병사 번호마다 지난 프레임의 자리
        private readonly Dictionary<uint, Vector3> moves = new Dictionary<uint, Vector3>();       // 병사 번호마다 이번 프레임에 움직인 거리
        private ParticleSystem.Particle[] sparks;   // 옮길 불꽃을 담는 자리

        private const float MIN_LIFE = 0.45f;     // 불꽃이 타는 가장 짧은 시간 (초)
        private const float MAX_LIFE = 0.65f;     // 불꽃이 타는 가장 긴 시간 (초)
        private const float RATE = 6f;            // 병사 하나가 1초에 뿜는 불꽃 수
        private const float FULL_RAGE = 10f;      // 불꽃이 가장 커지는 피해 배율
        private const float MIN_SIZE = 0.3f;      // 막 타기 시작한 불꽃의 크기 (m)
        private const float MAX_SIZE = 0.8f;      // 가장 큰 불꽃의 크기 (m)
        private const float BODY_RADIUS = 0.15f;  // 불꽃이 나오는 몸의 반지름 (m)
        private const float BODY_HEIGHT = 0.2f;   // 불꽃 밑동이 놓이는 가장 높은 곳, 발밑부터 여기까지 (m)

        /// <summary>부대가 불타는 중이면 불꽃이 병사를 따라가게 하고 산 병사마다 새로 뿜는다.</summary>
        /// <param name="army">볼 부대</param>
        public void Tick(UnitArmy army)
        {
            if (army.Rage <= 1d)
            {
                positions.Clear();
                return;
            }
            Follow(army);
            float heat = Mathf.Clamp01(Mathf.Log((float)army.Rage, FULL_RAGE));
            float chance = RATE * Time.deltaTime;
            foreach (Unit unit in army.Alive)
            {
                if (unit == null || !unit.IsTargetable || Random.value > chance) continue;
                Burn(unit, Mathf.Lerp(MIN_SIZE, MAX_SIZE, heat));
            }
        }

        /// <summary>병사가 지난 프레임부터 움직인 만큼 그 병사의 불꽃도 옮긴다.</summary>
        /// <param name="army">볼 부대</param>
        private void Follow(UnitArmy army)
        {
            moves.Clear();
            foreach (Unit unit in army.Alive)
            {
                if (unit == null) continue;
                uint id = GetId(unit);
                if (positions.TryGetValue(id, out Vector3 last)) moves[id] = unit.Position - last;
                positions[id] = unit.Position;
            }
            sparks ??= new ParticleSystem.Particle[flame.main.maxParticles];
            int count = flame.GetParticles(sparks);
            for (int i = 0; i < count; i++)
                if (moves.TryGetValue(sparks[i].randomSeed, out Vector3 move)) sparks[i].position += move;
            flame.SetParticles(sparks, count);
        }

        /// <summary>불꽃에 적어 둘 병사 번호를 구한다.</summary>
        /// <param name="unit">병사</param>
        /// <returns>병사마다 다른 번호</returns>
        private static uint GetId(Unit unit)
        {
            return (uint)unit.GetHashCode();
        }

        /// <summary>병사의 몸 둘레 한 곳에 불꽃 하나를 피운다.</summary>
        /// <param name="unit">불타는 병사</param>
        /// <param name="size">크기 배율 1인 병사의 불꽃 크기 (m)</param>
        private void Burn(Unit unit, float size)
        {
            Vector2 side = Random.insideUnitCircle * BODY_RADIUS;
            Vector3 offset = new Vector3(side.x, Random.Range(0f, BODY_HEIGHT), side.y);
            ParticleSystem.EmitParams spark = new ParticleSystem.EmitParams
            {
                position = unit.Position + offset * unit.Size,
                startSize = size * unit.Size,
                startLifetime = Random.Range(MIN_LIFE, MAX_LIFE),
                randomSeed = GetId(unit)   // 누구의 불꽃인지 적어 둔다
            };
            flame.Emit(spark, 1);
        }
    }
}
