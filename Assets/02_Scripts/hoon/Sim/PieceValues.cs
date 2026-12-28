using System.Collections.Generic;
using WagonSystem;

namespace Sim
{
    // 기물 하나의 가치표: 처음엔 가격(등급마다 2·4·6·8·10)을 그대로 쓰고, 판자는 빈 칸 점수로만 센다
    public class PieceValues
    {
        private readonly Dictionary<WagonPartData, double> values = new Dictionary<WagonPartData, double>();

        /// <summary>기물 가격으로 가치표를 만든다.</summary>
        /// <param name="pieces">기물 전체</param>
        /// <returns>가치표</returns>
        public static PieceValues FromPrices(IReadOnlyList<WagonPartData> pieces)
        {
            PieceValues table = new PieceValues();
            foreach (WagonPartData piece in pieces)
            {
                table.values[piece] = piece.Kind == EWagonPartKind.Plank ? 0d : piece.Price;
            }
            return table;
        }

        /// <summary>배운 가치표로 가치표를 만든다 (표에 없는 기물은 가격, 판자는 0).</summary>
        /// <param name="book">배운 가치표</param>
        /// <param name="pieces">기물 전체</param>
        /// <returns>가치표</returns>
        public static PieceValues FromBook(PieceValueBook book, IReadOnlyList<WagonPartData> pieces)
        {
            Dictionary<string, double> learned = new Dictionary<string, double>();
            foreach (PieceValueEntry entry in book.Entries)
            {
                learned[entry.Id] = entry.Value;
            }
            PieceValues table = new PieceValues();
            foreach (WagonPartData piece in pieces)
            {
                table.values[piece] = piece.Kind == EWagonPartKind.Plank ? 0d : learned.TryGetValue(piece.Id, out double value) ? value : piece.Price;
            }
            return table;
        }

        /// <summary>기물 가치를 찾는다.</summary>
        /// <param name="piece">기물</param>
        /// <returns>가치, 표에 없으면 가격</returns>
        public double Of(WagonPartData piece)
        {
            return values.TryGetValue(piece, out double value) ? value : piece.Price;
        }
    }
}
