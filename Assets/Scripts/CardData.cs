using UnityEngine;

[CreateAssetMenu(fileName = "NewCard", menuName = "Uginst/Card Data")]
public class CardData : ScriptableObject
{
    public enum CardType
    {
        Attack,
        Defense
    }

    [Header("기본 정보")]
    public string cardName;
    public CardType cardType;
    [TextArea]
    public string description;

    [Header("전투 수치")]
    public int cost = 1;
    public int basePower = 5;

    [Header("클래시 (림버스 스타일)")]
    [Tooltip("속도 롤 최솟값. 이 범위에서 랜덤 → 높으면 선공.")]
    public int speedMin = 3;

    [Tooltip("속도 롤 최댓값.")]
    public int speedMax = 6;

    [Tooltip("동전 수 (1~5). 동전이 많을수록 높은 위력 가능 but 낮아질 수도.")]
    public int coinCount = 2;

    [Tooltip("동전 앞면 1개당 추가 위력. coinPower × 앞면 수 = 보너스.")]
    public int coinPower = 3;

    [Header("상태이상 (화상)")]
    [Tooltip("이 카드가 부여하는 화상 위력. 0이면 화상 없음.")]
    public int burnPotency = 0;
    [Tooltip("이 카드가 부여하는 화상 횟수.")]
    public int burnCount = 0;

    [Header("비주얼")]
    public Sprite cardImage;
}
