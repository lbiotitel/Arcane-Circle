using System;
using System.Collections.Generic;
using System.IO;
using CastleSystem;
using UnityEngine;

namespace OnlineSystem
{
    // 병사 한 명이 지금 하는 일
    [Flags]
    public enum EUnitFlags : byte
    {
        None = 0,
        Walking = 1,
        FacingLeft = 2,
        RightSide = 4,   // 오른쪽 편으로 싸우는지
        Attacking = 8,   // 지난 장면 뒤로 때렸는지
        Hit = 16,        // 지난 장면 뒤로 맞았는지
        Ground = 32,     // 땅을 걷는 병사인지
        Giant = 64       // 밀리지 않는 거대 병사인지
    }

    // 한 장면 속 병사 한 명
    public struct UnitState
    {
        public ushort Id;
        public byte Look;          // 장면의 모습 이름 목록에서 몇째인지
        public float Size;
        public Vector3 Position;   // 두 성 가운데에서 잰 자리 (m)
        public EUnitFlags Flags;
        public EStatus? Status;    // 색과 파티클로 보일 상태이상, 없으면 null
    }

    // 지난 장면 뒤로 쏜 공격 하나, 탄은 받은 쪽이 데이터대로 날린다
    public struct ShotState
    {
        public float Lead;         // 장면보다 얼마나 먼저 쐈는지 (초)
        public bool IsTurret;
        public bool IsRightSide;   // 포탑이 오른쪽 성에 있는지
        public ushort Shooter;     // 병사 번호, 포탑이면 놓인 칸 번호
        public bool HasTarget;     // 병사를 노렸는지, 아니면 성벽처럼 정해진 자리
        public ushort Target;      // 노린 병사 번호
        public Vector3 Aim;        // 병사를 노리지 않았을 때 노린 자리, 두 성 가운데에서 잰다 (m)
    }

    // 지난 장면 뒤로 능력이 일으킨 폭발 하나
    public struct BlastState
    {
        public float Lead;         // 장면보다 얼마나 먼저 터졌는지 (초)
        public string Look;        // 폭발 프리팹 이름
        public float Size;
        public Vector3 Position;   // 두 성 가운데에서 잰 자리 (m)
    }

    // 지난 장면 뒤로 병사가 스킬을 쓰거나 받은 모습 하나
    public struct SkillState
    {
        public float Lead;      // 장면보다 얼마나 먼저 나왔는지 (초)
        public ushort Unit;     // 모습을 낼 병사 번호
        public byte Look;       // 장면의 이름 목록에서 스킬이 몇째인지
        public bool IsHit;      // 받은 쪽인지, 아니면 쓴 쪽
    }

    // 파티클로 보일 기물의 상태이상 하나
    public struct PieceStatusState
    {
        public ushort Cell;        // 기물이 놓인 칸 번호
        public bool IsRightSide;   // 오른쪽 성의 기물인지
        public EStatus Status;
    }

    // 대결의 한 장면: 계산하는 사람이 떠서 보내고, 받은 사람은 그대로 그린다 (왼쪽이 계산하는 사람의 성이다)
    public class DuelFrame
    {
        private const float POSITION_STEP = 0.005f;   // 보내는 좌표의 눈금 (m)
        private const float HEIGHT_STEP = 0.05f;      // 보내는 높이의 눈금 (m)
        private const float SIZE_STEP = 0.05f;        // 보내는 크기의 눈금 (배율)
        private const float LEAD_STEP = 0.005f;       // 보내는 앞선 시간의 눈금 (초)

        private const byte NO_STATUS = byte.MaxValue; // 상태이상이 없다는 표시

        private const byte TURRET_BIT = 1;            // 발사 한 건의 첫 바이트에 담는 표시
        private const byte RIGHT_SIDE_BIT = 2;
        private const byte HAS_TARGET_BIT = 4;

        public byte Match { get; set; }        // 대진 번호
        public float Time { get; set; }        // 보낸 컴퓨터의 시각 (초)
        public bool IsFighting { get; set; }   // 돌격했는지, 아니면 줄 서는 중
        public float Clock { get; set; }       // 돌격하고 지난 시간 (초)

        public float LeftHp { get; set; }
        public float LeftMaxHp { get; set; }
        public float RightHp { get; set; }
        public float RightMaxHp { get; set; }

        public List<string> Looks { get; } = new List<string>();   // 나온 병사 데이터와 스킬의 이름
        public List<UnitState> Units { get; } = new List<UnitState>();
        public List<PieceStatusState> PieceStatuses { get; } = new List<PieceStatusState>();   // 지금 걸려 있는 것 모두
        public List<ShotState> Shots { get; } = new List<ShotState>();      // 쏜 순서대로
        public List<BlastState> Blasts { get; } = new List<BlastState>();   // 터진 순서대로
        public List<SkillState> Skills { get; } = new List<SkillState>();   // 나온 순서대로

        /// <summary>풀지 않고 대진 번호만 읽는다.</summary>
        /// <param name="bytes">보낸 장면</param>
        /// <returns>대진 번호</returns>
        public static int MatchOf(byte[] bytes)
        {
            return bytes[0];
        }

        /// <summary>보낼 바이트로 바꾼다.</summary>
        /// <returns>바이트</returns>
        public byte[] Write()
        {
            using MemoryStream stream = new MemoryStream();
            using BinaryWriter writer = new BinaryWriter(stream);
            writer.Write(Match);
            writer.Write(Time);
            writer.Write(IsFighting);
            writer.Write(Clock);
            writer.Write(LeftHp);
            writer.Write(LeftMaxHp);
            writer.Write(RightHp);
            writer.Write(RightMaxHp);
            writer.Write((byte)Looks.Count);
            foreach (string look in Looks) writer.Write(look);
            writer.Write((ushort)Units.Count);
            foreach (UnitState unit in Units)
            {
                writer.Write(unit.Id);
                writer.Write(unit.Look);
                writer.Write(ToByte(unit.Size / SIZE_STEP));
                WritePosition(writer, unit.Position);
                writer.Write((byte)unit.Flags);
                writer.Write(unit.Status.HasValue ? (byte)unit.Status.Value : NO_STATUS);
            }
            writer.Write((ushort)PieceStatuses.Count);
            foreach (PieceStatusState piece in PieceStatuses)
            {
                writer.Write(piece.Cell);
                writer.Write(piece.IsRightSide);
                writer.Write((byte)piece.Status);
            }
            writer.Write((ushort)Shots.Count);
            foreach (ShotState shot in Shots) WriteShot(writer, shot);
            writer.Write((ushort)Blasts.Count);
            foreach (BlastState blast in Blasts)
            {
                writer.Write(ToByte(blast.Lead / LEAD_STEP));
                writer.Write(blast.Look);
                writer.Write(blast.Size);
                WritePosition(writer, blast.Position);
            }
            writer.Write((ushort)Skills.Count);
            foreach (SkillState skill in Skills)
            {
                writer.Write(ToByte(skill.Lead / LEAD_STEP));
                writer.Write(skill.Unit);
                writer.Write(skill.Look);
                writer.Write(skill.IsHit);
            }
            writer.Flush();
            return stream.ToArray();
        }

        /// <summary>병사는 풀지 않고 남은 성벽만 읽는다.</summary>
        /// <param name="bytes">보낸 장면</param>
        /// <returns>계산하는 사람과 상대의 성벽 체력</returns>
        public static (float left, float right) WallsOf(byte[] bytes)
        {
            using BinaryReader reader = new BinaryReader(new MemoryStream(bytes));
            DuelFrame frame = ReadHead(reader);
            return (frame.LeftHp, frame.RightHp);
        }

        /// <summary>장면 앞부분의 시각과 성벽 체력을 푼다.</summary>
        /// <param name="reader">받은 내용</param>
        /// <returns>병사가 아직 없는 장면</returns>
        private static DuelFrame ReadHead(BinaryReader reader)
        {
            return new DuelFrame
            {
                Match = reader.ReadByte(),
                Time = reader.ReadSingle(),
                IsFighting = reader.ReadBoolean(),
                Clock = reader.ReadSingle(),
                LeftHp = reader.ReadSingle(),
                LeftMaxHp = reader.ReadSingle(),
                RightHp = reader.ReadSingle(),
                RightMaxHp = reader.ReadSingle()
            };
        }

        /// <summary>받은 바이트를 장면으로 푼다.</summary>
        /// <param name="bytes">받은 장면</param>
        /// <returns>장면</returns>
        public static DuelFrame Read(byte[] bytes)
        {
            using BinaryReader reader = new BinaryReader(new MemoryStream(bytes));
            DuelFrame frame = ReadHead(reader);
            int lookCount = reader.ReadByte();
            for (int i = 0; i < lookCount; i++) frame.Looks.Add(reader.ReadString());
            int unitCount = reader.ReadUInt16();
            for (int i = 0; i < unitCount; i++)
            {
                UnitState unit = new UnitState { Id = reader.ReadUInt16(), Look = reader.ReadByte(), Size = reader.ReadByte() * SIZE_STEP };
                unit.Position = ReadPosition(reader);
                unit.Flags = (EUnitFlags)reader.ReadByte();
                byte status = reader.ReadByte();
                if (status != NO_STATUS) unit.Status = (EStatus)status;
                frame.Units.Add(unit);
            }
            int pieceCount = reader.ReadUInt16();
            for (int i = 0; i < pieceCount; i++) frame.PieceStatuses.Add(new PieceStatusState { Cell = reader.ReadUInt16(), IsRightSide = reader.ReadBoolean(), Status = (EStatus)reader.ReadByte() });
            int shotCount = reader.ReadUInt16();
            for (int i = 0; i < shotCount; i++) frame.Shots.Add(ReadShot(reader));
            int blastCount = reader.ReadUInt16();
            for (int i = 0; i < blastCount; i++)
            {
                BlastState blast = new BlastState { Lead = reader.ReadByte() * LEAD_STEP, Look = reader.ReadString(), Size = reader.ReadSingle() };
                blast.Position = ReadPosition(reader);
                frame.Blasts.Add(blast);
            }
            int skillCount = reader.ReadUInt16();
            for (int i = 0; i < skillCount; i++) frame.Skills.Add(new SkillState { Lead = reader.ReadByte() * LEAD_STEP, Unit = reader.ReadUInt16(), Look = reader.ReadByte(), IsHit = reader.ReadBoolean() });
            return frame;
        }

        /// <summary>발사 하나를 적는다.</summary>
        /// <param name="writer">적을 곳</param>
        /// <param name="shot">발사</param>
        private static void WriteShot(BinaryWriter writer, ShotState shot)
        {
            int bits = (shot.IsTurret ? TURRET_BIT : 0) | (shot.IsRightSide ? RIGHT_SIDE_BIT : 0) | (shot.HasTarget ? HAS_TARGET_BIT : 0);
            writer.Write((byte)bits);
            writer.Write(ToByte(shot.Lead / LEAD_STEP));
            writer.Write(shot.Shooter);
            if (shot.HasTarget) writer.Write(shot.Target);
            else WritePosition(writer, shot.Aim);
        }

        /// <summary>발사 하나를 읽는다.</summary>
        /// <param name="reader">읽을 곳</param>
        /// <returns>발사</returns>
        private static ShotState ReadShot(BinaryReader reader)
        {
            byte bits = reader.ReadByte();
            ShotState shot = new ShotState
            {
                IsTurret = (bits & TURRET_BIT) != 0,
                IsRightSide = (bits & RIGHT_SIDE_BIT) != 0,
                HasTarget = (bits & HAS_TARGET_BIT) != 0,
                Lead = reader.ReadByte() * LEAD_STEP,
                Shooter = reader.ReadUInt16()
            };
            if (shot.HasTarget) shot.Target = reader.ReadUInt16();
            else shot.Aim = ReadPosition(reader);
            return shot;
        }

        /// <summary>자리를 눈금에 맞춰 적는다.</summary>
        /// <param name="writer">적을 곳</param>
        /// <param name="position">자리</param>
        private static void WritePosition(BinaryWriter writer, Vector3 position)
        {
            writer.Write(ToShort(position.x / POSITION_STEP));
            writer.Write(ToByte(position.y / HEIGHT_STEP));
            writer.Write(ToShort(position.z / POSITION_STEP));
        }

        /// <summary>눈금에 맞춰 적힌 자리를 읽는다.</summary>
        /// <param name="reader">읽을 곳</param>
        /// <returns>자리</returns>
        private static Vector3 ReadPosition(BinaryReader reader)
        {
            float x = reader.ReadInt16() * POSITION_STEP;
            float y = reader.ReadByte() * HEIGHT_STEP;
            float z = reader.ReadInt16() * POSITION_STEP;
            return new Vector3(x, y, z);
        }

        /// <summary>좌우를 뒤집는다, 상대는 자기 성을 왼쪽에 두고 본다.</summary>
        public void Flip()
        {
            (LeftHp, RightHp) = (RightHp, LeftHp);
            (LeftMaxHp, RightMaxHp) = (RightMaxHp, LeftMaxHp);
            for (int i = 0; i < Units.Count; i++)
            {
                UnitState unit = Units[i];
                unit.Position.x = -unit.Position.x;
                unit.Flags ^= EUnitFlags.FacingLeft | EUnitFlags.RightSide;
                Units[i] = unit;
            }
            for (int i = 0; i < PieceStatuses.Count; i++)
            {
                PieceStatusState piece = PieceStatuses[i];
                piece.IsRightSide = !piece.IsRightSide;
                PieceStatuses[i] = piece;
            }
            for (int i = 0; i < Shots.Count; i++)
            {
                ShotState shot = Shots[i];
                shot.Aim.x = -shot.Aim.x;
                shot.IsRightSide = !shot.IsRightSide;
                Shots[i] = shot;
            }
            for (int i = 0; i < Blasts.Count; i++)
            {
                BlastState blast = Blasts[i];
                blast.Position.x = -blast.Position.x;
                Blasts[i] = blast;
            }
        }

        /// <summary>반올림해 1바이트 범위로 자른다.</summary>
        /// <param name="value">값</param>
        /// <returns>1바이트 값</returns>
        private static byte ToByte(float value)
        {
            return (byte)Mathf.Clamp(Mathf.RoundToInt(value), byte.MinValue, byte.MaxValue);
        }

        /// <summary>반올림해 2바이트 범위로 자른다.</summary>
        /// <param name="value">값</param>
        /// <returns>2바이트 값</returns>
        private static short ToShort(float value)
        {
            return (short)Mathf.Clamp(Mathf.RoundToInt(value), short.MinValue, short.MaxValue);
        }
    }
}
