using UnityEngine;

namespace CastleSystem
{
    // 불타는 병사들의 불꽃: 한 부대가 파티클 하나를 함께 쓰고, 피해 배율이 클수록 크게 탄다
    public class RageFlames : MonoBehaviour
    {
        [SerializeField] private ParticleSystem flame;

        private const float RATE = 10f;           // 병사 하나가 1초에 뿜는 불꽃 수
        private const float FULL_RAGE = 10f;      // 불꽃이 가장 커지는 피해 배율
        private const float MIN_SIZE = 0.15f;     // 막 타기 시작한 불꽃의 크기 (m)
        private const float MAX_SIZE = 0.5f;      // 가장 큰 불꽃의 크기 (m)
        private const float BODY_RADIUS = 0.18f;  // 불꽃이 나오는 몸의 반지름 (m)
        private const float BODY_HEIGHT = 0.25f;  // 불꽃이 나오는 몸 가운데 높이 (m)

        /// <summary>부대가 불타는 중이면 산 병사마다 몸에서 불꽃을 뿜는다.</summary>
        /// <param name="army">볼 부대</param>
        public void Tick(UnitArmy army)
        {
            if (army.Rage <= 1d) return;
            float heat = Mathf.Clamp01(Mathf.Log((float)army.Rage, FULL_RAGE));
            float chance = RATE * Time.deltaTime;
            foreach (Unit unit in army.Alive)
            {
                if (unit == null || !unit.IsTargetable || Random.value > chance) continue;
                Burn(unit, Mathf.Lerp(MIN_SIZE, MAX_SIZE, heat));
            }
        }

        /// <summary>병사의 몸 둘레 한 곳에 불꽃 하나를 피운다.</summary>
        /// <param name="unit">불타는 병사</param>
        /// <param name="size">크기 배율 1인 병사의 불꽃 크기 (m)</param>
        private void Burn(Unit unit, float size)
        {
            Vector3 offset = Vector3.up * BODY_HEIGHT + Random.insideUnitSphere * BODY_RADIUS;
            ParticleSystem.EmitParams spark = new ParticleSystem.EmitParams
            {
                position = unit.Position + offset * unit.Size,
                startSize = size * unit.Size
            };
            flame.Emit(spark, 1);
        }
    }
}
