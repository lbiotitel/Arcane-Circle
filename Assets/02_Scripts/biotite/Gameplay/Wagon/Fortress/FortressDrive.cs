using System.Collections.Generic;
using UnityEngine;

namespace WagonSystem
{
    // 이동 요새를 움직이는 부분의 공통 뼈대: 바닥 양옆에 어깨·들보·기둥을 세우고, 어깨마다 다리·바퀴·떠 있는 수정을 달게 한다
    public abstract class FortressDrive : MonoBehaviour
    {
        private const float SHOULDER_GAP = 0.02f;   // 바닥 옆면과 어깨 사이 틈 (m)

        protected FortressData Data { get; private set; }
        protected Transform Wagon { get; private set; }   // 발·바퀴를 땅에 붙일 기준인 마차 루트
        protected Rect Deck { get; private set; }         // 바닥 바깥 둘레 (x는 좌우, y는 앞뒤, 마차 로컬 m)
        protected float Traveled { get; private set; }    // 지금까지 간 거리 (m)
        public virtual float Lift => 0f;                  // 차체를 더 띄울 높이 (m)

        /// <summary>부모 아래에 "Drive" 오브젝트를 만들고 요새의 움직이는 방식에 맞는 움직임을 붙여 세운다.</summary>
        /// <param name="data">요새 겉모습</param>
        /// <param name="parent">Drive를 둘 부모</param>
        /// <param name="wagon">마차 루트</param>
        /// <param name="deck">바닥 바깥 둘레 (x는 좌우, y는 앞뒤, 마차 로컬 m)</param>
        /// <param name="traveled">지금까지 간 거리 (m)</param>
        /// <returns>세운 움직임</returns>
        public static FortressDrive Create(FortressData data, Transform parent, Transform wagon, Rect deck, float traveled)
        {
            GameObject root = new GameObject("Drive");
            root.transform.SetParent(parent, false);
            FortressDrive drive = data.Drive switch
            {
                EFortressDrive.Wheels => root.AddComponent<FortressWheels>(),
                EFortressDrive.Float => root.AddComponent<FortressFloat>(),
                _ => root.AddComponent<FortressLegs>(),
            };
            drive.Init(data, wagon, deck, traveled);
            return drive;
        }

        /// <summary>바닥 크기에 맞춰 어깨·들보·기둥과 다리나 바퀴를 만들고 선 자세를 잡는다.</summary>
        /// <param name="data">요새 겉모습</param>
        /// <param name="wagon">마차 루트</param>
        /// <param name="deck">바닥 바깥 둘레 (x는 좌우, y는 앞뒤, 마차 로컬 m)</param>
        /// <param name="traveled">지금까지 간 거리 (m)</param>
        public void Init(FortressData data, Transform wagon, Rect deck, float traveled)
        {
            Data = data;
            Wagon = wagon;
            Deck = deck;
            Traveled = traveled;
            List<Vector3> middles = new List<Vector3>();
            for (int pair = 0; pair < data.Pairs; pair++)
            {
                Transform left = AddShoulder(deck, pair, -1f);
                Transform right = AddShoulder(deck, pair, 1f);
                AddBeam(left.localPosition, right.localPosition);
                middles.Add((left.localPosition + right.localPosition) * 0.5f);
                if (pair < data.Pairs - 1) continue;
                AddPost(left);
                AddPost(right);
            }
            AddBeam(middles[middles.Count - 1], middles[0]);
            Pose(0f);
        }

        /// <summary>간 만큼 거리를 늘린다.</summary>
        /// <param name="step">이번에 간 거리 (m)</param>
        public void Advance(float step)
        {
            Traveled += step;
        }

        /// <summary>어깨에 다리나 바퀴를 단다.</summary>
        /// <param name="shoulder">어깨 가운데</param>
        /// <param name="side">왼쪽 -1, 오른쪽 1</param>
        /// <param name="along">앞뒤 자리 (맨 앞 1, 맨 뒤 -1)</param>
        /// <param name="pair">앞에서부터 쌍 번호</param>
        protected abstract void AddLimb(Transform shoulder, float side, float along, int pair);

        /// <summary>지금까지 간 거리에 맞춰 다리나 바퀴를 놓는다.</summary>
        /// <param name="deltaTime">프레임 시간 (초)</param>
        protected abstract void Pose(float deltaTime);

        /// <summary>차체가 움직인 뒤 다리나 바퀴를 맞춘다.</summary>
        private void LateUpdate()
        {
            Pose(Time.deltaTime);
        }

        /// <summary>바닥 옆에 어깨 하나를 만들고 다리나 바퀴를 단다.</summary>
        /// <param name="deck">바닥 바깥 둘레</param>
        /// <param name="pair">앞에서부터 쌍 번호</param>
        /// <param name="side">왼쪽 -1, 오른쪽 1</param>
        /// <returns>어깨 가운데</returns>
        private Transform AddShoulder(Rect deck, int pair, float side)
        {
            Bounds bounds = FortressData.BoundsOf(Data.ShoulderModel);
            float ratio = (float)pair / (Data.Pairs - 1);
            float z = Mathf.Lerp(deck.yMax - Data.ShoulderInset, deck.yMin + Data.ShoulderInset, ratio);
            float edge = side < 0f ? deck.xMin : deck.xMax;
            Transform shoulder = new GameObject("Shoulder").transform;
            shoulder.SetParent(transform, false);
            shoulder.localPosition = new Vector3(edge + side * (bounds.extents.x + SHOULDER_GAP), Data.HipHeight, z);
            Instantiate(Data.ShoulderModel, shoulder).transform.localPosition = Vector3.down * bounds.center.y;
            AddLimb(shoulder, side, 1f - 2f * ratio, pair);
            return shoulder;
        }

        /// <summary>두 점 사이에 들보를 늘려 놓는다.</summary>
        /// <param name="from">시작 점 (로컬)</param>
        /// <param name="to">끝 점 (로컬)</param>
        private void AddBeam(Vector3 from, Vector3 to)
        {
            Transform beam = Instantiate(Data.BeamModel, transform).transform;
            beam.localPosition = from;
            beam.localRotation = Quaternion.FromToRotation(Vector3.up, to - from);
            beam.localScale = new Vector3(1f, (to - from).magnitude / FortressData.HeightOf(Data.BeamModel), 1f);
        }

        /// <summary>어깨 위에 기둥을 세우고 꼭대기에 연기를 단다.</summary>
        /// <param name="shoulder">어깨 가운데</param>
        private void AddPost(Transform shoulder)
        {
            if (Data.PostModel == null) return;
            Transform post = Instantiate(Data.PostModel, shoulder).transform;
            post.localPosition = Vector3.up * FortressData.BoundsOf(Data.ShoulderModel).extents.y;
            if (Data.SmokePrefab != null) Instantiate(Data.SmokePrefab, post).transform.localPosition = Vector3.up * FortressData.HeightOf(Data.PostModel);
        }
    }
}
