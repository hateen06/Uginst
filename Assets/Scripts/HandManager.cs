using System.Collections.Generic;
using UnityEngine;

public class HandManager : MonoBehaviour
{
    [Header("카드 프리팹")]
    [SerializeField] private GameObject cardPrefab;

    [Header("손패 레이아웃")]
    [SerializeField] private float arcRadius = 800f;
    [SerializeField] private float maxArcAngle = 30f;
    [SerializeField] private float cardSpacing = 120f;
    [SerializeField] private float maxCardWidth = 150f;

    private List<CardUI> _hand = new List<CardUI>();
    private Canvas _canvas;
    private RectTransform _rectTransform;

    private void Awake()
    {
        _canvas = GetComponentInParent<Canvas>();
        _rectTransform = GetComponent<RectTransform>();
    }

    // DeckManager.StartTurn() → DrawOneCard() → AddCard() 순서로 호출됨

    public void AddCard(CardData data)
    {
        if (cardPrefab == null)
        {
            Debug.LogError("[HandManager] cardPrefab이 비어있음!");
            return;
        }

        GameObject cardObj = Instantiate(cardPrefab, transform);
        CardUI cardUI = cardObj.GetComponent<CardUI>();

        if (cardUI == null)
        {
            Debug.LogError("[HandManager] cardPrefab에 CardUI 컴포넌트가 없음!");
            Destroy(cardObj);
            return;
        }

        cardUI.Setup(data, this, _canvas);
        _hand.Add(cardUI);

        ArrangeCards();
    }

    public void OnCardPlayed(CardUI card)
    {
        _hand.Remove(card);
        ArrangeCards();
    }

    /// <summary>
    /// 턴 종료 시 손패 UI 전부 제거. DeckManager에서 호출.
    /// </summary>
    public void DiscardAllCards()
    {
        foreach (var card in _hand)
        {
            if (card != null && card.gameObject != null)
            {
                // TODO: 오브젝트 풀링으로 최적화 예정
                Destroy(card.gameObject);
            }
        }
        _hand.Clear();
    }

    // 부채꼴 레이아웃 계산:
    // 각도 범위 = min(maxArcAngle, (n-1)*7°)
    // 각 카드 위치: x = sin(θ)*radius, y = (cos(θ)-1)*radius*보정
    private void ArrangeCards()
    {
        int count = _hand.Count;
        if (count == 0) return;

        if (count == 1)
        {
            _hand[0].SetHomePosition(Vector2.zero);
            _hand[0].transform.localRotation = Quaternion.identity;
            return;
        }

        float totalAngle = Mathf.Min(maxArcAngle, (count - 1) * 7f);
        float angleStep = totalAngle / (count - 1);
        float startAngle = totalAngle / 2f;

        for (int i = 0; i < count; i++)
        {
            float angle = startAngle - angleStep * i;
            float angleRad = angle * Mathf.Deg2Rad;

            float x = Mathf.Sin(angleRad) * arcRadius * -1f;
            float y = (Mathf.Cos(angleRad) - 1f) * arcRadius * 0.3f;

            Vector2 pos = new Vector2(x, y);
            _hand[i].SetHomePosition(pos);
            _hand[i].transform.localRotation = Quaternion.Euler(0, 0, angle);
        }
    }
}
