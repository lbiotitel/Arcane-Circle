using System.Collections.Generic;
using System.Text;
using Cysharp.Threading.Tasks;
using Items;
using Relics;
using Shop;
using UISystem;
using UnityEngine;

namespace Pot
{
    // 마법의 항아리, 마법서 2권을 받아 끓인 뒤 PotOdds 결과대로 새 마법서를 내보낸다
    public class MagicPot : MonoBehaviour
    {
        private const string EMPTY_TEXT = "마법서 2권을 넣으세요";

        [SerializeField] private float[] baseSuccess = { 0.85f, 0.75f, 0.65f, 0.5f, 0.35f };   // 높은 쪽 등급별 기본 성공률 (노말~신화)
        [SerializeField, Range(0f, 1f)] private float gapDecay = 0.35f;     // 등급 차이 한 칸마다 곱하는 값
        [SerializeField, Range(0f, 1f)] private float keepShare = 0.7f;     // 성공 못 한 나머지 중 유지 비율
        [SerializeField, Range(0f, 1f)] private float gaugeStep = 0.05f;    // 게이지 한 칸당 성공률 보너스
        [SerializeField, Min(0)] private int gaugeMax = 5;
        [SerializeField, Min(0f)] private float brewDuration = 1.5f;
        [SerializeField] private EItemGrade grandGrade = EItemGrade.Legend;   // 이 등급 이상이 나오면 빛기둥·합창
        [SerializeField] private float popSpeed = 3f;                        // 결과 책이 튀어나오는 속도
        [SerializeField] private PotCatcher catcher;
        [SerializeField] private PotEffect effect;
        [SerializeField] private Transform spawnPoint;   // 결과 책이 나올 위치, 앞(z)으로 튀어나온다

        private List<SpellBookData> pool;   // 스킬이 있는 마법서 전체 (데이터 라벨에서 받음), 준비 전엔 null
        private PotOdds odds;
        private System.Random random;
        private SpellBookData first;   // 먼저 넣은 책, 없으면 null
        private bool brewing;          // 둘째 책을 받은 뒤 결과가 나올 때까지

        /// <summary>확률 계산기를 만들고 비동기 준비를 시작한다.</summary>
        private void Start()
        {
            odds = new PotOdds(baseSuccess, gapDecay, keepShare, gaugeStep, gaugeMax);
            random = new System.Random();
            SetupAsync().Forget();
        }

        /// <summary>데이터 라벨 로드를 기다려 마법서 목록을 받고, 감지 구역을 구독한 뒤 빈 항아리 안내를 띄운다.</summary>
        /// <returns>준비가 끝나면 완료되는 작업</returns>
        private async UniTaskVoid SetupAsync()
        {
            await Managers.Resource.LoadAsync(Defines.Resource.Label.DATA);
            if (this == null)
            {
                return;
            }
            pool = Managers.Resource.GetAll<SpellBookData>().FindAll(book => book.Skill != null);
            catcher.OnItemEntered += HandleItemEntered;
            effect.ShowText(EMPTY_TEXT);
        }

        /// <summary>감지 구역 구독을 해제한다.</summary>
        private void OnDestroy()
        {
            if (catcher != null)
            {
                catcher.OnItemEntered -= HandleItemEntered;
            }
        }

        /// <summary>넣을 수 있는 마법서면 빨아들이고, 아니면 튕겨 낸다. 둘째 책이면 끓이기 시작한다.</summary>
        /// <param name="item">감지 구역에 들어온 물건</param>
        private void HandleItemEntered(PickableItem item)
        {
            SpellBookData book = FindBook(item);
            if (brewing || book == null || !odds.CanInsert(book.Grade))
            {
                catcher.Reject(item);
                return;
            }
            if (first == null)
            {
                first = book;
                catcher.Absorb(item, () =>
                {
                    effect.PlayInsert();
                    effect.ShowText(BuildOddsText(book));
                });
                return;
            }
            SpellBookData a = first;
            first = null;
            brewing = true;
            catcher.Absorb(item, () => BrewAsync(a, book).Forget());
        }

        /// <summary>끓이는 연출 뒤 결과를 뽑아 연출하고, 성공·유지면 새 책을 내보낸다.</summary>
        /// <param name="a">먼저 넣은 책</param>
        /// <param name="b">나중에 넣은 책</param>
        /// <returns>결과가 나오면 완료되는 작업</returns>
        private async UniTaskVoid BrewAsync(SpellBookData a, SpellBookData b)
        {
            effect.PlayInsert();
            effect.ShowText(string.Empty);
            effect.PlayBrew(brewDuration);
            await UniTask.Delay(System.TimeSpan.FromSeconds(brewDuration), cancellationToken: destroyCancellationToken);
            PotOutcome outcome = odds.Mix(a.Grade, b.Grade, random);
            SpellBookData result = outcome.Result == EPotResult.Fail ? null : PickBook(outcome.Grade);
            Color color = result != null ? ShopFormat.GradeColor(result.Grade) : Color.white;
            effect.PlayResult(outcome.Result, color, result != null && result.Grade >= grandGrade);
            if (result != null)
            {
                Spawn(result);
            }
            brewing = false;
            effect.ShowText(EMPTY_TEXT);
            HoonManagers.Relics.Acquire(HoonManagers.Relics.TryRoll(ERelicSource.Pot, (float)random.NextDouble()));
        }

        /// <summary>물건의 마법서 데이터를 반환한다.</summary>
        /// <param name="item">찾을 물건</param>
        /// <returns>합성할 수 있는 마법서 데이터, 마법서가 아니거나 스킬이 없으면 null</returns>
        private SpellBookData FindBook(PickableItem item)
        {
            SpellBookData book = item.Data as SpellBookData;
            return book != null && pool.Contains(book) ? book : null;
        }

        /// <summary>그 등급 마법서 중 하나를 무작위로 고른다.</summary>
        /// <param name="grade">고를 등급</param>
        /// <returns>고른 마법서, 그 등급이 없으면 null</returns>
        private SpellBookData PickBook(EItemGrade grade)
        {
            List<SpellBookData> candidates = pool.FindAll(book => book.Grade == grade);
            return candidates.Count > 0 ? candidates[random.Next(candidates.Count)] : null;
        }

        /// <summary>결과 책을 만들어 감지 구역이 무시하게 하고 앞쪽 위로 튀어나오게 한다.</summary>
        /// <param name="book">나올 마법서</param>
        private void Spawn(SpellBookData book)
        {
            GameObject spawned = Instantiate(book.Prefab, spawnPoint.position, spawnPoint.rotation);
            if (spawned.TryGetComponent(out PickableItem pickable))
            {
                pickable.Init(book);
                catcher.Ignore(pickable);   // 감지 구역 안에서 나오므로 다시 빨려 들지 않게
            }
            if (spawned.TryGetComponent(out Rigidbody body))
            {
                body.linearVelocity = (spawnPoint.forward * 1.2f + Vector3.up) * popSpeed;
            }
        }

        /// <summary>먼저 넣은 책과 둘째 책 등급별 성공·유지·실패 확률표를 만든다.</summary>
        /// <param name="book">먼저 넣은 책</param>
        /// <returns>리치 텍스트 확률표</returns>
        private string BuildOddsText(SpellBookData book)
        {
            StringBuilder text = new StringBuilder();
            text.AppendLine($"{Colored(book.Grade, book.DisplayName)} + ?");
            text.AppendLine("<size=80%>성공 / 유지 / 실패</size>");
            for (EItemGrade grade = EItemGrade.Normal; odds.CanInsert(grade); grade++)
            {
                PotChance chance = odds.GetChance(book.Grade, grade);
                EItemGrade next = odds.GetSuccessGrade(book.Grade, grade);
                text.AppendLine($"+{Colored(grade, GradeStyle.GetName(grade))} → {Colored(next, GradeStyle.GetName(next))}  {Percent(chance.Success)} / {Percent(chance.Keep)} / {Percent(chance.Fail)}");
            }
            return text.ToString();
        }

        /// <summary>글자를 등급 색으로 감싼다.</summary>
        /// <param name="grade">색을 정할 등급</param>
        /// <param name="text">감쌀 글자</param>
        /// <returns>색 태그를 붙인 글자</returns>
        private static string Colored(EItemGrade grade, string text)
        {
            return $"<color=#{ColorUtility.ToHtmlStringRGB(ShopFormat.GradeColor(grade))}>{text}</color>";
        }

        /// <summary>확률을 퍼센트 글자로 바꾼다. 1% 미만은 소수 첫째 자리까지.</summary>
        /// <param name="chance">0~1 확률</param>
        /// <returns>퍼센트 글자</returns>
        private static string Percent(double chance)
        {
            return chance < 0.01d ? $"{chance * 100d:0.0}%" : $"{chance * 100d:0}%";
        }
    }
}
