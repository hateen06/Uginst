using System.Collections.Generic;
using UnityEngine;

// AI 레벨별 전략:
// Random(0)   — 완전 랜덤 (초보자/패닉 적)
// Reactive(1) — 플레이어 카드 타입에 반응
// Adaptive(2) — HP/SP 상황 전체를 보고 전략 전환
//
// ClashManager → EnemyAI 단방향 의존. EnemyAI가 ClashManager를 참조하면 순환참조 위험.
public class EnemyAI : MonoBehaviour
{
    [Header("적 스킬 카드 풀")]
    [SerializeField] private List<CardData> skillPool = new List<CardData>();

    [Header("AI 설정")]
    [SerializeField] private AILevel aiLevel = AILevel.Reactive;

    [SerializeField] private UnitStatus playerStatus;  // Level 2: 플레이어 상태 참조
    [SerializeField] private UnitStatus enemyStatus;   // Level 2: 자신 상태 참조

    [Header("가중치 (Level 1+)")]
    [SerializeField] [Range(0f, 1f)] private float attackBias = 0.7f;  // 공격 카드 선호도

    private CardData _lastSelectedCard = null;  // 연속 같은 카드 방지

    public CardData LastSelectedCard => _lastSelectedCard;

    public enum AILevel
    {
        Random,    // 레벨 0
        Reactive,  // 레벨 1
        Adaptive   // 레벨 2
    }

    /// <summary>
    /// ClashManager에서 호출. 이번 클래시에 쓸 스킬을 반환.
    /// </summary>
    public CardData SelectSkill(CardData playerCard = null)
    {
        if (skillPool == null || skillPool.Count == 0)
        {
            Debug.LogWarning("[EnemyAI] skillPool이 비어있음! 적 행동 불가.");
            return null;
        }

        List<CardData> validCards = skillPool.FindAll(c => c != null);
        if (validCards.Count == 0)
        {
            Debug.LogWarning("[EnemyAI] 유효한 카드가 없음!");
            return null;
        }

        CardData selected = aiLevel switch
        {
            AILevel.Random   => SelectRandom(validCards),
            AILevel.Reactive => SelectReactive(validCards, playerCard),
            AILevel.Adaptive => SelectAdaptive(validCards, playerCard),
            _                => SelectRandom(validCards)
        };

        _lastSelectedCard = selected;
        Debug.Log($"[EnemyAI] 스킬 선택 (레벨: {aiLevel}): {selected?.cardName}");
        return selected;
    }

    private CardData SelectRandom(List<CardData> cards)
    {
        int idx = Random.Range(0, cards.Count);
        return cards[idx];
    }

    // 플레이어 공격 → 위력 높은 공격으로 클래시
    // 플레이어 방어 or 공격 카드 없음 → 공격으로 돌진
    private CardData SelectReactive(List<CardData> cards, CardData playerCard)
    {
        if (playerCard == null) return SelectRandom(cards);

        List<CardData> attackCards  = cards.FindAll(c => c.cardType == CardData.CardType.Attack);
        List<CardData> defenseCards = cards.FindAll(c => c.cardType == CardData.CardType.Defense);

        if (playerCard.cardType == CardData.CardType.Attack)
        {
            if (attackCards.Count > 0 && Random.value < attackBias)
            {
                attackCards.Sort((a, b) => b.basePower.CompareTo(a.basePower));
                return attackCards[0];
            }
        }

        if (attackCards.Count > 0)
        {
            // 직전 카드와 다른 것 선택 (반복 방지)
            foreach (var card in attackCards)
            {
                if (card != _lastSelectedCard) return card;
            }
            return attackCards[0];
        }

        return SelectRandom(cards);
    }

    // HP/SP 임계값 기반 전략 전환:
    // 자신 HP 30% 이하 → 최강 공격 / 플레이어 HP 30% 이하 → 마무리 공격
    // 자신 SP 40% 이하 → 방어 / 기본 → Reactive 전략
    private CardData SelectAdaptive(List<CardData> cards, CardData playerCard)
    {
        float selfHPRatio    = enemyStatus  != null ? enemyStatus.HPRatio  : 1f;
        float selfSPRatio    = enemyStatus  != null ? enemyStatus.SPRatio  : 1f;
        float playerHPRatio  = playerStatus != null ? playerStatus.HPRatio : 1f;

        List<CardData> attackCards  = cards.FindAll(c => c.cardType == CardData.CardType.Attack);
        List<CardData> defenseCards = cards.FindAll(c => c.cardType == CardData.CardType.Defense);

        if (selfHPRatio < 0.3f && attackCards.Count > 0)
        {
            attackCards.Sort((a, b) => b.basePower.CompareTo(a.basePower));
            Debug.Log("[EnemyAI] 위기 상황 → 최강 공격 선택");
            return attackCards[0];
        }

        if (playerHPRatio < 0.3f && attackCards.Count > 0)
        {
            attackCards.Sort((a, b) => b.basePower.CompareTo(a.basePower));
            Debug.Log("[EnemyAI] 플레이어 HP 낮음 → 마무리 공격");
            return attackCards[0];
        }

        if (selfSPRatio < 0.4f && defenseCards.Count > 0)
        {
            Debug.Log("[EnemyAI] SP 낮음 → 방어 선택");
            return SelectRandom(defenseCards);
        }

        return SelectReactive(cards, playerCard);
    }

    /// <summary>
    /// 가장 높은 위력의 카드 반환. ClashManager 폴백에서도 사용.
    /// </summary>
    public CardData GetStrongestCard()
    {
        if (skillPool == null || skillPool.Count == 0) return null;

        CardData strongest = skillPool[0];
        foreach (var card in skillPool)
        {
            if (card != null && card.basePower > strongest.basePower)
                strongest = card;
        }
        return strongest;
    }

    /// <summary>
    /// 스킬 풀에 카드 추가 (전투 중 새 스킬 획득 시).
    /// </summary>
    public void AddSkill(CardData card)
    {
        if (card != null && !skillPool.Contains(card))
        {
            skillPool.Add(card);
            Debug.Log($"[EnemyAI] 스킬 추가: {card.cardName}");
        }
    }
}
