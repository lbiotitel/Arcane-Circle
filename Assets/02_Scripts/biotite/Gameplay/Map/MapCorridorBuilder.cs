using System.Collections.Generic;
using Enemies;
using UnityEngine;

namespace Maps
{
    // 방을 정면으로 일직선으로 잇는다: 방마다 아치형 숲 벽·천장, 밟는 바닥과 흙길, 소품, 반딧불, 조명, 끝을 막는 블록 벽
    public class MapCorridorBuilder : MonoBehaviour
    {
        private const float PATH_HEIGHT = 0.015f;    // 바닥 위로 띄우는 높이, 깜빡임 방지 (m)
        private const float WALL_SPRITE_INSET = 0.5f;   // 벽 소품을 벽에서 띄우는 거리 (m)
        private const float DECOR_MARGIN = 1f;          // 바닥 소품을 방 앞뒤 끝에서 띄우는 거리 (m)
        private const float BACK_WALL_GAP = 1f;         // 출발 구간 뒤 벽을 시작점에서 뒤로 띄우는 거리 (m)
        private const float LIGHT_DROP = 0.5f;          // 조명을 천장 아래로 내리는 거리 (m)
        private const float FIREFLY_LIFETIME = 6f;
        private const float GROUND_THICKNESS = 1f;      // 바닥 충돌체 두께, 윗면이 바닥 높이 (m)

        [SerializeField] private MapWorldLayout layout;
        [SerializeField] private MapThemeData theme;

        private readonly List<RoomGate> gates = new List<RoomGate>();   // gates[n] = n번 방 끝 벽
        private Transform root;   // 이번 지도에서 만든 장식의 부모
        private System.Random random;

        /// <summary>이전 방을 지우고 방 수만큼 일직선으로 새로 만든다. 배치는 시드로 정해 매번 같다.</summary>
        /// <param name="seed">지도 시드</param>
        /// <param name="roomCount">방 수 (출발 구간 포함)</param>
        public void Build(int seed, int roomCount)
        {
            Clear();
            random = new System.Random(seed);
            root = new GameObject("Corridor").transform;
            root.SetParent(transform, false);
            for (int room = 0; room < roomCount; room++) BuildRoom(room, room == roomCount - 1);
            CreateEndWall(0, -BACK_WALL_GAP, Vector3.forward);
        }

        /// <summary>방 끝의 블록 벽을 부순다.</summary>
        /// <param name="room">끝 벽을 열 방 번호</param>
        public void OpenGate(int room)
        {
            if (room >= 0 && room < gates.Count) gates[room].Open();
        }

        /// <summary>만든 방을 모두 지운다.</summary>
        public void Clear()
        {
            if (root != null) Destroy(root.gameObject);
            root = null;
            gates.Clear();
        }

        /// <summary>방 하나의 벽·천장·바닥·소품·반딧불·조명과 끝 벽(마지막 방은 막힌 벽)을 만든다.</summary>
        /// <param name="room">방 번호</param>
        /// <param name="last">마지막 방인지</param>
        private void BuildRoom(int room, bool last)
        {
            float length = layout.RoomLength;
            BuildShell(room, length);
            BuildFloor(room, length);
            BuildDecor(room, length);
            BuildFireflies(room, length);
            BuildLight(room, length);
            if (last) CreateEndWall(room, length, -Vector3.forward);
            else BuildGate(room, length);
        }

        /// <summary>좌우 벽, 위 모서리 아치, 천장을 세운다.</summary>
        /// <param name="room">방 번호</param>
        /// <param name="length">방 길이 (m)</param>
        private void BuildShell(int room, float length)
        {
            float half = theme.RoomWidth * 0.5f;
            float height = theme.WallHeight;
            float arch = theme.ArchSize;
            float archWidth = arch * Mathf.Sqrt(2f);
            for (int side = -1; side <= 1; side += 2)
            {
                CreateQuad("Wall", theme.HedgeMaterial, new Vector2(length, height), Point(room, side * half, length * 0.5f, height * 0.5f), Local(Vector3.right * -side), Local(Vector3.up));
                Vector3 archFacing = new Vector3(-side, -1f, 0f).normalized;
                CreateQuad("Arch", theme.HedgeMaterial, new Vector2(archWidth, length), Point(room, side * (half - arch * 0.5f), length * 0.5f, height - arch * 0.5f), Local(archFacing), Local(Vector3.forward));
            }
            CreateQuad("Ceiling", theme.CanopyMaterial, new Vector2(theme.RoomWidth - arch * 2f, length), Point(room, 0f, length * 0.5f, height), Local(Vector3.down), Local(Vector3.forward));
        }

        /// <summary>방 폭만큼 바닥을 깔고 밟을 충돌체를 둔 뒤 가운데에 흙길을 깐다.</summary>
        /// <param name="room">방 번호</param>
        /// <param name="length">방 길이 (m)</param>
        private void BuildFloor(int room, float length)
        {
            CreateQuad("Ground", theme.GroundMaterial, new Vector2(theme.RoomWidth, length), Point(room, 0f, length * 0.5f, 0f), Local(Vector3.up), Local(Vector3.forward));
            BoxCollider ground = new GameObject("GroundCollider").AddComponent<BoxCollider>();
            ground.transform.SetParent(root, false);
            ground.transform.SetPositionAndRotation(Point(room, 0f, length * 0.5f, -GROUND_THICKNESS * 0.5f), layout.Facing);
            ground.size = new Vector3(theme.RoomWidth, GROUND_THICKNESS, length);
            CreateQuad("Path", theme.PathMaterial, new Vector2(theme.PathWidth, length), Point(room, 0f, length * 0.5f, PATH_HEIGHT), Local(Vector3.up), Local(Vector3.forward));
        }

        /// <summary>벽 밑에 나무·덤불을 줄지어 세우고, 길과 벽 사이에 꽃·고사리를 흩는다.</summary>
        /// <param name="room">방 번호</param>
        /// <param name="length">방 길이 (m)</param>
        private void BuildDecor(int room, float length)
        {
            float half = theme.RoomWidth * 0.5f;
            for (float z = theme.WallSpriteStep * 0.5f; z < length; z += theme.WallSpriteStep)
            {
                for (int side = -1; side <= 1; side += 2) CreateBillboard(Pick(theme.WallSprites), Point(room, side * (half - WALL_SPRITE_INSET), z + Jitter(theme.WallSpriteStep * 0.3f), 0f), Range(theme.WallScale));
            }
            float inner = theme.PathWidth * 0.5f + DECOR_MARGIN;
            float outer = half - WALL_SPRITE_INSET * 2f;
            for (int i = 0; i < theme.FloorDecorPerRoom && outer > inner; i++)
            {
                float side = random.Next(2) == 0 ? -1f : 1f;
                float x = side * Mathf.Lerp(inner, outer, (float)random.NextDouble());
                float z = Mathf.Lerp(DECOR_MARGIN, length - DECOR_MARGIN, (float)random.NextDouble());
                CreateBillboard(Pick(theme.FloorSprites), Point(room, x, z, 0f), Range(theme.FloorScale));
            }
        }

        /// <summary>방 안에 떠다니는 반딧불 파티클을 만든다.</summary>
        /// <param name="room">방 번호</param>
        /// <param name="length">방 길이 (m)</param>
        private void BuildFireflies(int room, float length)
        {
            if (theme.FirefliesPerRoom <= 0 || theme.FireflyMaterial == null) return;
            GameObject holder = new GameObject("Fireflies");
            holder.transform.SetParent(root, false);
            holder.transform.SetPositionAndRotation(Point(room, 0f, length * 0.5f, theme.WallHeight * 0.5f), layout.Facing);
            ParticleSystem particles = holder.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = particles.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = FIREFLY_LIFETIME;
            main.startSpeed = 0.1f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
            main.startColor = theme.FireflyColor;
            main.maxParticles = theme.FirefliesPerRoom;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = theme.FirefliesPerRoom / FIREFLY_LIFETIME;
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(theme.RoomWidth, theme.WallHeight, length);
            ParticleSystem.NoiseModule noise = particles.noise;
            noise.enabled = true;
            noise.strength = 0.4f;
            noise.frequency = 0.3f;
            ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
            fade.enabled = true;
            Gradient gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            holder.GetComponent<ParticleSystemRenderer>().sharedMaterial = theme.FireflyMaterial;
            particles.Play();
        }

        /// <summary>방 가운데 천장 아래에 조명을 단다.</summary>
        /// <param name="room">방 번호</param>
        /// <param name="length">방 길이 (m)</param>
        private void BuildLight(int room, float length)
        {
            Light light = new GameObject("RoomLight").AddComponent<Light>();
            light.transform.SetParent(root, false);
            light.transform.position = Point(room, 0f, length * 0.5f, theme.WallHeight - LIGHT_DROP);
            light.type = LightType.Point;
            light.color = theme.RoomLightColor;
            light.intensity = theme.RoomLightIntensity;
            light.range = theme.RoomLightRange;
        }

        /// <summary>방 끝에 블록 벽을 쌓는다.</summary>
        /// <param name="room">방 번호</param>
        /// <param name="length">방 길이 (m)</param>
        private void BuildGate(int room, float length)
        {
            RoomGate gate = new GameObject("Gate").AddComponent<RoomGate>();
            gate.transform.SetParent(root, false);
            gate.transform.SetPositionAndRotation(Point(room, 0f, length, 0f), layout.Facing);
            gate.Build(theme.RoomWidth, theme.WallHeight, theme.GateBlockSize, theme.GateMaterial, theme.TileSize, random);
            gates.Add(gate);
        }

        /// <summary>방을 가로막는 막힌 벽을 세운다.</summary>
        /// <param name="room">방 번호</param>
        /// <param name="along">방 시작에서 앞으로 거리 (m)</param>
        /// <param name="facing">보이는 면이 향할 방향 (지도 기준)</param>
        private void CreateEndWall(int room, float along, Vector3 facing)
        {
            CreateQuad("EndWall", theme.HedgeMaterial, new Vector2(theme.RoomWidth, theme.WallHeight), Point(room, 0f, along, theme.WallHeight * 0.5f), Local(facing), Local(Vector3.up));
        }

        /// <summary>반복 무늬 재질을 크기에 맞춰 깐 충돌 없는 평면을 만든다.</summary>
        /// <param name="quadName">오브젝트 이름</param>
        /// <param name="material">재질</param>
        /// <param name="size">가로·세로 (m)</param>
        /// <param name="position">가운데 월드 위치</param>
        /// <param name="facing">보이는 면이 향할 월드 방향</param>
        /// <param name="up">평면 세로 방향</param>
        private void CreateQuad(string quadName, Material material, Vector2 size, Vector3 position, Vector3 facing, Vector3 up)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = quadName;
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(root, false);
            quad.transform.SetPositionAndRotation(position, Quaternion.LookRotation(-facing, up));   // 쿼드는 -z 쪽 면이 보인다
            quad.transform.localScale = new Vector3(size.x, size.y, 1f);
            MeshRenderer meshRenderer = quad.GetComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = material;
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            block.SetVector("_BaseMap_ST", new Vector4(size.x / theme.TileSize, size.y / theme.TileSize, 0f, 0f));
            meshRenderer.SetPropertyBlock(block);
        }

        /// <summary>항상 카메라를 향하는 스프라이트를 세운다 (좌우 뒤집기는 무작위).</summary>
        /// <param name="sprite">그릴 스프라이트</param>
        /// <param name="position">발 위치</param>
        /// <param name="scale">크기 배율</param>
        private void CreateBillboard(Sprite sprite, Vector3 position, float scale)
        {
            SpriteRenderer spriteRenderer = new GameObject(sprite.name).AddComponent<SpriteRenderer>();
            spriteRenderer.transform.SetParent(root, false);
            spriteRenderer.transform.position = position;
            spriteRenderer.transform.localScale = Vector3.one * scale;
            spriteRenderer.sprite = sprite;
            spriteRenderer.sharedMaterial = theme.SpriteMaterial;
            spriteRenderer.flipX = random.Next(2) == 0;
            spriteRenderer.gameObject.AddComponent<SpriteBillboard>();
        }

        /// <summary>방 기준 좌표를 월드 위치로 바꾼다.</summary>
        /// <param name="room">방 번호</param>
        /// <param name="side">가운데에서 오른쪽으로 (m)</param>
        /// <param name="along">방 시작에서 앞으로 (m)</param>
        /// <param name="height">바닥에서 위로 (m)</param>
        /// <returns>월드 위치</returns>
        private Vector3 Point(int room, float side, float along, float height)
        {
            return layout.GetRoomStart(room) + layout.Facing * new Vector3(side, height, along);
        }

        /// <summary>지도 기준 방향을 월드 방향으로 바꾼다.</summary>
        /// <param name="direction">지도 기준 방향 (+z 앞, +x 오른쪽)</param>
        /// <returns>월드 방향</returns>
        private Vector3 Local(Vector3 direction)
        {
            return layout.Facing * direction;
        }

        /// <summary>목록에서 하나를 무작위로 고른다.</summary>
        /// <param name="sprites">고를 목록</param>
        /// <returns>고른 스프라이트</returns>
        private Sprite Pick(Sprite[] sprites)
        {
            return sprites[random.Next(sprites.Length)];
        }

        /// <summary>최소·최대 사이 무작위 값을 구한다.</summary>
        /// <param name="range">x 최소, y 최대</param>
        /// <returns>무작위 값</returns>
        private float Range(Vector2 range)
        {
            return Mathf.Lerp(range.x, range.y, (float)random.NextDouble());
        }

        /// <summary>-amount ~ amount 사이 무작위 값을 구한다.</summary>
        /// <param name="amount">최대 흔들림</param>
        /// <returns>무작위 값</returns>
        private float Jitter(float amount)
        {
            return ((float)random.NextDouble() * 2f - 1f) * amount;
        }
    }
}
