using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using CastleSystem;

namespace RunSystem.Tests
{
    // StatusFactory의 조회·생성·누락 검사 검증
    public class StatusFactoryTests
    {
        private List<StatusData> datas;

        // 종류마다의 실제 데이터를 모은다
        [SetUp]
        public void SetUp()
        {
            datas = Enum.GetValues(typeof(EStatus)).Cast<EStatus>().Select(StatusFactory.Get).ToList();
        }

        // 찾은 데이터의 종류가 물어본 종류와 같다
        [Test]
        public void Get_EveryStatus_ReturnsMatchingData()
        {
            foreach (EStatus status in Enum.GetValues(typeof(EStatus))) Assert.AreEqual(status, StatusFactory.Get(status).Type);
        }

        // 만들 때마다 새 인스턴스이고 데이터는 함께 쓴다
        [Test]
        public void Create_Twice_ReturnsNewInstancesSharingData()
        {
            StatusInstance first = StatusFactory.Create(EStatus.Burn);
            StatusInstance second = StatusFactory.Create(EStatus.Burn);
            Assert.AreNotSame(first, second);
            Assert.AreSame(first.Data, second.Data);
            Assert.IsFalse(first.IsActive);
        }

        // 빠진 종류가 있으면 예외를 던지고 전의 데이터를 남긴다
        [Test]
        public void Init_MissingStatus_ThrowsAndKeepsPrevious()
        {
            Assert.Throws<InvalidOperationException>(() => StatusFactory.Init(datas.Where(data => data.Type != EStatus.Poison)));
            Assert.AreEqual(EStatus.Poison, StatusFactory.Get(EStatus.Poison).Type);
        }

        // 같은 종류가 둘이면 예외를 던진다
        [Test]
        public void Init_DuplicateStatus_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => StatusFactory.Init(datas.Append(datas[0])));
        }
    }
}
