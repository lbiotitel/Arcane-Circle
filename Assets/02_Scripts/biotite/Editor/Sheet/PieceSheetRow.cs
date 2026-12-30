using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Items;
using RunSystem;
using UnityEngine;
using CastleSystem;

namespace EditorTools.PieceSheet
{
    // 기물 시트 '기물 개편안' 탭 한 줄 (CSV로 내보낸 것을 머리글 이름으로 읽는다)
    public class PieceSheetRow
    {
        private const char BODY = '■';   // 모양·별 자리 그림에서 몸이 차지하는 칸
        private const char STAR = '★';   // 별 자리 그림의 별 칸
        private const string DROPPED = "폐지";   // 게임에서 뺀 기물의 상태, 읽지 않고 건너뛴다

        private static readonly Dictionary<string, EItemGrade> grades = new Dictionary<string, EItemGrade>
        {
            { "노말", EItemGrade.Normal }, { "레어", EItemGrade.Rare }, { "유니크", EItemGrade.Unique }, { "레전드", EItemGrade.Legend }, { "신화", EItemGrade.Mythic },
        };
        private static readonly Dictionary<string, EPieceKind> kinds = new Dictionary<string, EPieceKind>
        {
            { "판자", EPieceKind.Plank }, { "포탑", EPieceKind.Turret }, { "타워", EPieceKind.Turret }, { "장갑", EPieceKind.Armor }, { "엔진", EPieceKind.Engine },
            { "짐칸", EPieceKind.Cargo }, { "지원 장치", EPieceKind.Support }, { "룬석", EPieceKind.Rune }, { "막사", EPieceKind.Barracks },
        };
        private static readonly Dictionary<string, EPieceTag> tags = new Dictionary<string, EPieceTag>
        {
            { "#소환", EPieceTag.Summon }, { "#포격", EPieceTag.Artillery }, { "#폭발", EPieceTag.Explosion }, { "#방어", EPieceTag.Defense }, { "#속도", EPieceTag.Speed }, { "#강화", EPieceTag.Boost },
        };
        private static readonly Dictionary<string, EFaction> factions = new Dictionary<string, EFaction>
        {
            { "공용", EFaction.Common }, { "오크", EFaction.Orc }, { "엘프", EFaction.Elf }, { "데몬", EFaction.Demon }, { "드워프", EFaction.Dwarf },
            { "인간", EFaction.Human }, { "해적", EFaction.Pirate }, { "언데드", EFaction.Undead },
        };

        public string Id { get; private set; }
        public string Name { get; private set; }
        public EItemGrade Grade { get; private set; }
        public bool IsTower { get; private set; }
        public EPieceKind Kind { get; private set; }
        public List<EPieceTag> Tags { get; } = new List<EPieceTag>();
        public List<Vector2Int> Shape { get; } = new List<Vector2Int>();   // 왼쪽 위 기준, y는 뒤쪽 (시트 모양의 줄 번호)
        public List<Vector2Int> Stars { get; private set; }                 // 모양과 같은 기준의 별 칸, 시트가 비었거나 잘못됐으면 null
        public float ReinforceGap { get; private set; }   // 막사의 지원군이 나오는 간격 (초), 비었으면 0
        public int Price { get; private set; }
        public EFaction Faction { get; private set; }

        public string Stats { get; private set; }    // 기본 수치 글
        public string Effect { get; private set; }   // 효과 글
        public string Flavor { get; private set; }   // 카드에 보일 소개 글
        public bool Flying { get; private set; }     // 이동 열이 공중인지

        /// <summary>CSV 전체를 읽어 id가 있는 줄만 돌려준다.</summary>
        /// <param name="csv">CSV 글 (첫 줄은 머리글)</param>
        /// <param name="warnings">읽지 못한 줄을 적을 목록</param>
        /// <returns>시트 줄 목록</returns>
        public static List<PieceSheetRow> Parse(string csv, List<string> warnings)
        {
            List<List<string>> table = ReadCsv(csv);
            List<PieceSheetRow> rows = new List<PieceSheetRow>();
            if (table.Count == 0) return rows;
            Dictionary<string, int> columns = Columns(table[0]);
            for (int i = 1; i < table.Count; i++)
            {
                List<string> cells = table[i];
                string id = Cell(cells, columns, "id");
                if (string.IsNullOrEmpty(id) || Cell(cells, columns, "상태") == DROPPED) continue;
                PieceSheetRow row = FromCells(cells, columns, out string error);
                if (row == null)
                {
                    warnings.Add($"{id}: {error}");
                    continue;
                }
                if (!row.ReadStars(Cell(cells, columns, "별 자리"))) warnings.Add($"{id}: 별 자리의 ■가 모양과 달라 별을 바꾸지 않음");
                rows.Add(row);
            }
            return rows;
        }

        /// <summary>한 줄의 칸들을 기물 줄로 바꾼다.</summary>
        /// <param name="cells">그 줄의 칸</param>
        /// <param name="columns">머리글 이름 → 칸 번호</param>
        /// <param name="error">실패했을 때의 까닭</param>
        /// <returns>기물 줄, 읽을 수 없으면 null</returns>
        private static PieceSheetRow FromCells(List<string> cells, Dictionary<string, int> columns, out string error)
        {
            PieceSheetRow row = new PieceSheetRow { Id = Cell(cells, columns, "id"), Name = Cell(cells, columns, "이름") };
            string grade = Cell(cells, columns, "등급");
            string kind = Cell(cells, columns, "종류");
            string faction = Cell(cells, columns, "출신");
            row.IsTower = grade == "타워";
            error = null;
            if (!row.IsTower && !grades.ContainsKey(grade)) error = $"모르는 등급 '{grade}'";
            else if (!kinds.ContainsKey(kind)) error = $"모르는 종류 '{kind}'";
            else if (!factions.ContainsKey(faction)) error = $"모르는 출신 '{faction}'";
            if (error != null) return null;
            row.Grade = row.IsTower ? EItemGrade.Normal : grades[grade];
            row.Kind = kinds[kind];
            row.Faction = factions[faction];
            foreach (string tag in Cell(cells, columns, "태그").Split(' ')) if (tags.TryGetValue(tag.Trim(), out EPieceTag value)) row.Tags.Add(value);
            row.Shape.AddRange(FindCells(Cell(cells, columns, "모양"), BODY));
            if (row.Shape.Count == 0) row.Shape.Add(Vector2Int.zero);
            row.Price = (int)ToFloat(Cell(cells, columns, "가격"));
            row.Stats = Cell(cells, columns, "기본 수치");
            row.Effect = Cell(cells, columns, "효과");
            row.Flavor = Cell(cells, columns, "소개");
            row.ReinforceGap = ToFloat(Cell(cells, columns, "지원 간격"));
            row.Flying = Cell(cells, columns, "이동") == "공중";
            return row;
        }

        /// <summary>별 자리 그림을 읽는다 (비었으면 그대로 둔다).</summary>
        /// <param name="picture">별 자리 글 (예: ".★./★■./...")</param>
        /// <returns>비었거나 그림의 몸이 모양과 같은지</returns>
        private bool ReadStars(string picture)
        {
            if (picture.Length == 0) return true;
            List<Vector2Int> body = FindCells(picture, BODY);
            if (body.Count == 0) return false;
            Vector2Int shift = FindCorner(Shape) - FindCorner(body);   // 그림은 별 때문에 몸이 안쪽에서 시작한다
            if (!new HashSet<Vector2Int>(Shape).SetEquals(body.ConvertAll(cell => cell + shift))) return false;
            Stars = FindCells(picture, STAR).ConvertAll(cell => cell + shift);
            return true;
        }

        /// <summary>그림에서 그 글자가 있는 칸을 찾는다.</summary>
        /// <param name="picture">'/'로 줄을 나눈 그림</param>
        /// <param name="mark">찾을 글자</param>
        /// <returns>칸 (x는 글자, y는 줄 번호)</returns>
        private static List<Vector2Int> FindCells(string picture, char mark)
        {
            List<Vector2Int> found = new List<Vector2Int>();
            string[] lines = picture.Split('/');
            for (int y = 0; y < lines.Length; y++)
                for (int x = 0; x < lines[y].Length; x++) if (lines[y][x] == mark) found.Add(new Vector2Int(x, y));
            return found;
        }

        /// <summary>칸들을 감싸는 네모의 왼쪽 위를 찾는다.</summary>
        /// <param name="cells">칸 (하나 이상)</param>
        /// <returns>왼쪽 위 칸</returns>
        private static Vector2Int FindCorner(List<Vector2Int> cells)
        {
            Vector2Int corner = cells[0];
            foreach (Vector2Int cell in cells) corner = Vector2Int.Min(corner, cell);
            return corner;
        }

        /// <summary>머리글마다 칸 번호를 적는다 (같은 이름이 둘이면 앞의 것).</summary>
        /// <param name="header">머리글 줄</param>
        /// <returns>머리글 → 칸 번호</returns>
        private static Dictionary<string, int> Columns(List<string> header)
        {
            Dictionary<string, int> columns = new Dictionary<string, int>();
            for (int i = 0; i < header.Count; i++) if (!columns.ContainsKey(header[i].Trim())) columns[header[i].Trim()] = i;
            return columns;
        }

        /// <summary>머리글이 그 이름으로 시작하는 칸의 글을 읽는다.</summary>
        /// <param name="cells">그 줄의 칸</param>
        /// <param name="columns">머리글 → 칸 번호</param>
        /// <param name="prefix">머리글 앞부분 (예: "모양", "가격")</param>
        /// <returns>칸 글, 없으면 빈 글</returns>
        private static string Cell(List<string> cells, Dictionary<string, int> columns, string prefix)
        {
            foreach (KeyValuePair<string, int> column in columns)
            {
                if (column.Key != prefix && !column.Key.StartsWith(prefix + " ") && !column.Key.StartsWith(prefix + "(")) continue;
                return column.Value < cells.Count ? cells[column.Value].Trim() : string.Empty;
            }
            return string.Empty;
        }

        /// <summary>수 글을 읽는다.</summary>
        /// <param name="value">수 글</param>
        /// <returns>수, 비었거나 수가 아니면 0</returns>
        private static float ToFloat(string value)
        {
            return float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float result) ? result : 0f;
        }

        /// <summary>따옴표 칸과 칸 안 줄바꿈을 지원하며 CSV를 칸 목록으로 나눈다.</summary>
        /// <param name="text">CSV 글</param>
        /// <returns>줄마다의 칸 목록</returns>
        internal static List<List<string>> ReadCsv(string text)
        {
            List<List<string>> table = new List<List<string>>();
            List<string> row = new List<string>();
            StringBuilder cell = new StringBuilder();
            bool quoted = false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (quoted)
                {
                    if (c == '"' && i + 1 < text.Length && text[i + 1] == '"') cell.Append(text[++i]);
                    else if (c == '"') quoted = false;
                    else cell.Append(c);
                    continue;
                }
                if (c == '"') quoted = true;
                else if (c == ',')
                {
                    row.Add(cell.ToString());
                    cell.Clear();
                }
                else if (c == '\n')
                {
                    row.Add(cell.ToString());
                    cell.Clear();
                    table.Add(row);
                    row = new List<string>();
                }
                else if (c != '\r') cell.Append(c);
            }
            if (cell.Length > 0 || row.Count > 0)
            {
                row.Add(cell.ToString());
                table.Add(row);
            }
            return table;
        }
    }
}
