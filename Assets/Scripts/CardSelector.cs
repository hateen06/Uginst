using UnityEngine;

// 키보드 입력으로 카드 선택. 나중에 UI 시스템으로 교체 예정.
// 입력과 행동을 분리해서, 입력 방식이 바뀌어도 PlayerBattle 수정 불필요.
public class CardSelector : MonoBehaviour
{
    [Header("보유 카드")]
    [SerializeField] private CardData attackCard;   // 1번 키에 매핑
    [SerializeField] private CardData defenseCard;  // 2번 키에 매핑

    [Header("플레이어")]
    [SerializeField] private PlayerBattle player;

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1) && attackCard != null)
        {
            Debug.Log($"[CardSelector] 공격 카드 사용: {attackCard.cardName}");
            player.UseCard(attackCard);
        }

        if (Input.GetKeyDown(KeyCode.Alpha2) && defenseCard != null)
        {
            Debug.Log($"[CardSelector] 방어 카드 사용: {defenseCard.cardName}");
            player.UseCard(defenseCard);
        }
    }
}
