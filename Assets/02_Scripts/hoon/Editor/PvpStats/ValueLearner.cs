using System;
using System.Collections.Generic;
using Pvp;
using WagonSystem;

namespace PvpStats
{
    // 대결 기록으로 기물 가치를 배운다: 승률 = σ(k·가격 차 + 기물 보정 차 + b), 보정은 릿지로 0 쪽에 묶어 뉴턴법으로 풀고, 배운 가치 = 가격 + 보정 / k
    public static class ValueLearner
    {
        public const double RIDGE = 2d;   // 보정을 0 쪽으로 끄는 힘 (보정마다 가짜 대결 몇 판쯤의 무게)
        private const int MAX_STEPS = 30;          // 뉴턴법 최대 횟수
        private const double STOP_CHANGE = 1e-7d;   // 값이 이보다 덜 바뀌면 멈춘다
        private const int HOLDOUT_EVERY = 5;   // 봇 다섯 중 하나의 대결은 시험용으로 남긴다
        private const double PRICE_UNIT = 10d;   // 가격 차를 이 단위로 나눠 배운다 (다른 값과 크기를 맞춤)

        /// <summary>대결 기록으로 기물 가치를 배우고 남겨 둔 대결로 잰다.</summary>
        /// <param name="rows">대결 기록</param>
        /// <param name="pieces">id → 기물</param>
        /// <param name="ridge">릿지 힘</param>
        /// <returns>학습 결과</returns>
        public static LearnResult Learn(IReadOnlyList<DuelRow> rows, IReadOnlyDictionary<string, WagonPartData> pieces, double ridge)
        {
            Dictionary<string, int> index = new Dictionary<string, int>();
            List<string> ids = new List<string>();
            List<Sample> train = new List<Sample>();
            List<Sample> test = new List<Sample>();
            Dictionary<int, int> games = new Dictionary<int, int>();
            foreach (DuelRow row in rows)
            {
                Sample sample = new Sample(row.Won);
                sample.PriceGap = (Add(sample, row.Pieces, 1, pieces, index, ids) - Add(sample, row.EnemyPieces, -1, pieces, index, ids)) / PRICE_UNIT;
                foreach (int piece in sample.Counts.Keys)
                {
                    games.TryGetValue(piece, out int count);
                    games[piece] = count + 1;
                }
                (IsHoldout(row.PlayerId) ? test : train).Add(sample);
            }
            Model model = new Model(ids.Count, true);
            Model baseline = new Model(ids.Count, false);
            Fit(train, ridge, model);
            Fit(train, ridge, baseline);
            double k = model.K / PRICE_UNIT;
            LearnResult result = new LearnResult { PriceScale = k, SideBias = model.B, TrainSamples = train.Count, TestSamples = test.Count };
            Evaluate(test, model, out double accuracy, out double logLoss);
            Evaluate(test, baseline, out double baseAccuracy, out double baseLogLoss);
            result.Accuracy = accuracy;
            result.LogLoss = logLoss;
            result.BaselineAccuracy = baseAccuracy;
            result.BaselineLogLoss = baseLogLoss;
            for (int i = 0; i < ids.Count; i++)
            {
                int price = pieces[ids[i]].Price;
                double value = k > 0d ? price + model.D(i) / k : price;   // k가 0 이하면 가격과 비교할 단위가 없어 가격 그대로
                games.TryGetValue(i, out int count);
                result.Values.Add(new PieceValue(ids[i], price, value, count));
            }
            return result;
        }

        /// <summary>한쪽 기물을 표본에 더하고 가격 합을 낸다 (판자와 모르는 id는 뺀다).</summary>
        /// <param name="sample">표본</param>
        /// <param name="list">기물 id 목록</param>
        /// <param name="sign">우리 쪽 +1, 상대 쪽 -1</param>
        /// <param name="pieces">id → 기물</param>
        /// <param name="index">id → 보정 번호</param>
        /// <param name="ids">보정 번호 → id</param>
        /// <returns>그쪽 가격 합</returns>
        private static double Add(Sample sample, IReadOnlyList<string> list, int sign, IReadOnlyDictionary<string, WagonPartData> pieces, Dictionary<string, int> index, List<string> ids)
        {
            double price = 0d;
            if (list == null)
            {
                return price;
            }
            foreach (string id in list)
            {
                if (!pieces.TryGetValue(id, out WagonPartData piece) || piece.Kind == EWagonPartKind.Plank)
                {
                    continue;
                }
                if (!index.TryGetValue(id, out int i))
                {
                    i = ids.Count;
                    index[id] = i;
                    ids.Add(id);
                }
                sample.Counts.TryGetValue(i, out int count);
                sample.Counts[i] = count + sign;
                price += piece.Price;
            }
            return price;
        }

        /// <summary>평균 로그 손실 + 릿지를 뉴턴법으로 줄인다 (손실이 늘면 걸음을 반으로).</summary>
        /// <param name="train">학습 표본</param>
        /// <param name="ridge">릿지 힘</param>
        /// <param name="model">고칠 모델</param>
        private static void Fit(List<Sample> train, double ridge, Model model)
        {
            if (train.Count == 0)
            {
                return;
            }
            int size = model.Theta.Length;
            double penalty = ridge / train.Count;
            double loss = Loss(train, penalty, model);
            for (int step = 0; step < MAX_STEPS; step++)
            {
                double[] grad = new double[size];
                double[,] hess = new double[size, size];
                List<int> features = new List<int>();
                List<double> amounts = new List<double>();
                foreach (Sample sample in train)
                {
                    double p = Sigmoid(model.Logit(sample));
                    double error = p - (sample.Won ? 1d : 0d);
                    double weight = p * (1d - p);
                    model.Features(sample, features, amounts);
                    for (int a = 0; a < features.Count; a++)
                    {
                        grad[features[a]] += error * amounts[a];
                        for (int b = 0; b < features.Count; b++)
                        {
                            hess[features[a], features[b]] += weight * amounts[a] * amounts[b];
                        }
                    }
                }
                for (int i = 0; i < size; i++)
                {
                    grad[i] /= train.Count;
                    for (int j = 0; j < size; j++)
                    {
                        hess[i, j] /= train.Count;
                    }
                    double extra = i >= 2 ? 2d * penalty : 1e-9d;   // k·b는 릿지 없이, 행렬이 풀리게만 아주 작게
                    grad[i] += i >= 2 ? 2d * penalty * model.Theta[i] : 0d;
                    hess[i, i] += extra;
                }
                double[] move = Solve(hess, grad);
                double before = loss;
                double scale = 1d;
                double[] old = (double[])model.Theta.Clone();
                while (true)
                {
                    for (int i = 0; i < size; i++)
                    {
                        model.Theta[i] = old[i] - scale * move[i];
                    }
                    loss = Loss(train, penalty, model);
                    if (loss <= before || scale < 1e-4d)
                    {
                        break;
                    }
                    scale *= 0.5d;
                }
                double change = 0d;
                foreach (double m in move)
                {
                    change = Math.Max(change, Math.Abs(m * scale));
                }
                if (change < STOP_CHANGE)
                {
                    return;
                }
            }
        }

        /// <summary>평균 로그 손실 + 릿지를 잰다.</summary>
        /// <param name="train">학습 표본</param>
        /// <param name="penalty">보정마다 릿지 무게</param>
        /// <param name="model">모델</param>
        /// <returns>손실</returns>
        private static double Loss(List<Sample> train, double penalty, Model model)
        {
            double loss = 0d;
            foreach (Sample sample in train)
            {
                double z = model.Logit(sample);
                loss += sample.Won ? Math.Log(1d + Math.Exp(-z)) : Math.Log(1d + Math.Exp(z));
            }
            loss /= train.Count;
            for (int i = 2; i < model.Theta.Length; i++)
            {
                loss += penalty * model.Theta[i] * model.Theta[i];
            }
            return loss;
        }

        /// <summary>대칭 양의 정부호 행렬 식을 촐레스키 분해로 푼다 (H x = g).</summary>
        /// <param name="matrix">행렬 (분해하며 바뀐다)</param>
        /// <param name="vector">오른쪽 값</param>
        /// <returns>해</returns>
        private static double[] Solve(double[,] matrix, double[] vector)
        {
            int n = vector.Length;
            for (int j = 0; j < n; j++)
            {
                double sum = matrix[j, j];
                for (int k = 0; k < j; k++)
                {
                    sum -= matrix[j, k] * matrix[j, k];
                }
                matrix[j, j] = Math.Sqrt(Math.Max(sum, 1e-12d));
                for (int i = j + 1; i < n; i++)
                {
                    double value = matrix[i, j];
                    for (int k = 0; k < j; k++)
                    {
                        value -= matrix[i, k] * matrix[j, k];
                    }
                    matrix[i, j] = value / matrix[j, j];
                }
            }
            double[] x = new double[n];
            for (int i = 0; i < n; i++)
            {
                double value = vector[i];
                for (int k = 0; k < i; k++)
                {
                    value -= matrix[i, k] * x[k];
                }
                x[i] = value / matrix[i, i];
            }
            for (int i = n - 1; i >= 0; i--)
            {
                double value = x[i];
                for (int k = i + 1; k < n; k++)
                {
                    value -= matrix[k, i] * x[k];
                }
                x[i] = value / matrix[i, i];
            }
            return x;
        }

        /// <summary>남겨 둔 표본으로 정확도와 평균 로그 손실을 잰다.</summary>
        /// <param name="test">시험 표본</param>
        /// <param name="model">모델</param>
        /// <param name="accuracy">맞힌 비율</param>
        /// <param name="logLoss">평균 로그 손실</param>
        private static void Evaluate(List<Sample> test, Model model, out double accuracy, out double logLoss)
        {
            accuracy = 0d;
            logLoss = 0d;
            if (test.Count == 0)
            {
                return;
            }
            foreach (Sample sample in test)
            {
                double p = Math.Min(1d - 1e-9d, Math.Max(1e-9d, Sigmoid(model.Logit(sample))));
                accuracy += (p >= 0.5d) == sample.Won ? 1d : 0d;
                logLoss -= sample.Won ? Math.Log(p) : Math.Log(1d - p);
            }
            accuracy /= test.Count;
            logLoss /= test.Count;
        }

        /// <summary>봇 이름으로 시험용 대결인지 정한다 (같은 런의 대결은 한쪽에만 들어간다).</summary>
        /// <param name="playerId">봇 이름</param>
        /// <returns>시험용인지</returns>
        private static bool IsHoldout(string playerId)
        {
            uint hash = 2166136261u;
            foreach (char c in playerId ?? "")
            {
                hash = (hash ^ c) * 16777619u;
            }
            return hash % HOLDOUT_EVERY == 0;
        }

        /// <summary>로지스틱 함수.</summary>
        /// <param name="x">로짓</param>
        /// <returns>확률</returns>
        private static double Sigmoid(double x)
        {
            return 1d / (1d + Math.Exp(-x));
        }

        // 대결 하나: 가격 차(PRICE_UNIT 단위), 기물마다 (우리 개수 − 상대 개수), 결과
        private class Sample
        {
            public double PriceGap { get; set; }
            public Dictionary<int, int> Counts { get; } = new Dictionary<int, int>();
            public bool Won { get; }

            /// <summary>결과만 담은 표본을 만든다.</summary>
            /// <param name="won">이겼는지</param>
            public Sample(bool won)
            {
                Won = won;
            }
        }

        // 값 묶음 Theta = [k(PRICE_UNIT 단위), b, 기물 보정 d...] (가격만 쓰는 모델은 d가 없다)
        private class Model
        {
            public double[] Theta { get; }
            public double K => Theta[0];
            public double B => Theta[1];

            /// <summary>0에서 시작하는 모델을 만든다.</summary>
            /// <param name="pieceCount">기물 수</param>
            /// <param name="usesPieces">기물 보정을 쓸지</param>
            public Model(int pieceCount, bool usesPieces)
            {
                Theta = new double[2 + (usesPieces ? pieceCount : 0)];
            }

            /// <summary>기물 보정을 찾는다.</summary>
            /// <param name="piece">기물 번호</param>
            /// <returns>보정, 가격만 쓰는 모델이면 0</returns>
            public double D(int piece)
            {
                return 2 + piece < Theta.Length ? Theta[2 + piece] : 0d;
            }

            /// <summary>표본의 로짓을 낸다.</summary>
            /// <param name="sample">표본</param>
            /// <returns>로짓</returns>
            public double Logit(Sample sample)
            {
                double z = K * sample.PriceGap + B;
                foreach (KeyValuePair<int, int> count in sample.Counts)
                {
                    z += D(count.Key) * count.Value;
                }
                return z;
            }

            /// <summary>표본에서 이 모델이 쓰는 값 번호와 크기를 뽑는다.</summary>
            /// <param name="sample">표본</param>
            /// <param name="features">값 번호 (비우고 채운다)</param>
            /// <param name="amounts">크기 (비우고 채운다)</param>
            public void Features(Sample sample, List<int> features, List<double> amounts)
            {
                features.Clear();
                amounts.Clear();
                features.Add(0);
                amounts.Add(sample.PriceGap);
                features.Add(1);
                amounts.Add(1d);
                if (Theta.Length <= 2)
                {
                    return;
                }
                foreach (KeyValuePair<int, int> count in sample.Counts)
                {
                    if (count.Value != 0)
                    {
                        features.Add(2 + count.Key);
                        amounts.Add(count.Value);
                    }
                }
            }
        }
    }
}
