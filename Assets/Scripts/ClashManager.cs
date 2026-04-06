using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ClashManager : MonoBehaviour
{
    [Header("참조")]
    [SerializeField] private UnitStatus playerStatus;   // SP → 동전 확률 계산
    [SerializeField] private UnitStatus enemyStatus;
    [SerializeField] private PlayerBattle playerBattle;
    [SerializeField] private EnemyAI enemyAI;
    [SerializeField] private ClashUI clashUI;

    [Header("클래시 설정")]
    [SerializeField] private float coinFlipDelay = 0.4f;        // 동전 하나 뒤집는 간격
    [SerializeField] private float clashResultDelay = 1.0f;     // 결과 표시 후 공격까지 대기

    private bool _isClashing = false;
    private CardData _pendingPlayerCard = null;

    // DeckManager, BattleUI 등이 구독해서 독립적으로 처리
    public event System.Action<ClashData> OnClashStarted;
    public event System.Action<ClashData> OnClashResolved;
    public event System.Action<bool>      OnCoinFlipped;
    public event System.Action            OnClashComplete;   // DeckManager가 턴 종료 트리거로 구독

    public bool IsClashing => _isClashing;
    public CardData PendingPlayerCard => _pendingPlayerCard;

    /// <summary>
    /// 플레이어가 카드를 드래그해서 사용할 때 호출.
    /// 클래시 코루틴을 시작한다.
    /// </summary>
    public void RequestClash(CardData playerCard)
    {
        if (_isClashing)
        {
            Debug.LogWarning("[ClashManager] 클래시 도중 중복 요청 무시");
            return;
        }

        if (playerCard == null)
        {
            Debug.LogError("[ClashManager] playerCard가 null!");
            return;
        }

        _pendingPlayerCard = playerCard;
        StartCoroutine(ClashRoutine(playerCard));
    }

    // 클래시 메인 흐름:
    // ① 적 스킬 선택 → ② 속도 롤 → ③ UI 열기 → ④ 동전 뒤집기
    // → ⑤ 위력 판정 → ⑥ 결과 대기 → ⑦ 피해 적용 → ⑧ 완료 이벤트
    private IEnumerator ClashRoutine(CardData playerCard)
    {
        _isClashing = true;
        Debug.Log($"[ClashManager] ★ 클래시 시작! 플레이어: {playerCard.cardName}");

        // ① 적 스킬 선택 — EnemyAI에 위임 (AI 로직 변경 시 여기는 수정 불필요)
        CardData enemyCard = null;
        if (enemyAI != null)
            enemyCard = enemyAI.SelectSkill();

        // 적 카드 없음 → 플레이어 자동 승리
        if (enemyCard == null)
        {
            Debug.Log("[ClashManager] 적 스킬 없음 → 플레이어 자동 승리");
            ClashData autoWin = new ClashData(playerCard, null);
            autoWin.result = ClashResult.PlayerWin;
            autoWin.damageDealt = playerCard.basePower;
            ApplyClashResult(autoWin);
            OnClashComplete?.Invoke();
            _isClashing = false;
            _pendingPlayerCard = null;
            yield break;
        }

        // ② 속도 롤 — 범위 내 랜덤이라 선공 불확실성 생김
        int playerSpeed = RollSpeed(playerCard);
        int enemySpeed  = RollSpeed(enemyCard);

        Debug.Log($"[ClashManager] 속도 롤 → 플레이어: {playerSpeed}, 적: {enemySpeed}");

        // ③ ClashData 생성 + UI 열기
        ClashData clashData = new ClashData(playerCard, enemyCard);
        clashData.playerSpeedRoll = playerSpeed;
        clashData.enemySpeedRoll  = enemySpeed;

        OnClashStarted?.Invoke(clashData);

        yield return new WaitForSeconds(0.3f);

        // ④ 동전 뒤집기 — 속도 순서로 (동점이면 플레이어 우선)
        bool playerGoesFirst = playerSpeed >= enemySpeed;

        if (playerGoesFirst)
        {
            yield return StartCoroutine(FlipCoins(playerCard, playerStatus, clashData.playerCoinResults, true));
            yield return new WaitForSeconds(coinFlipDelay);
            yield return StartCoroutine(FlipCoins(enemyCard, enemyStatus, clashData.enemyCoinResults, false));
        }
        else
        {
            yield return StartCoroutine(FlipCoins(enemyCard, enemyStatus, clashData.enemyCoinResults, false));
            yield return new WaitForSeconds(coinFlipDelay);
            yield return StartCoroutine(FlipCoins(playerCard, playerStatus, clashData.playerCoinResults, true));
        }

        // ⑤ 위력 계산 + 승패 판정
        clashData.playerFinalPower = CalculatePower(playerCard, clashData.playerCoinResults);
        clashData.enemyFinalPower  = CalculatePower(enemyCard,  clashData.enemyCoinResults);

        Debug.Log($"[ClashManager] 최종 위력 → 플레이어: {clashData.playerFinalPower}, 적: {clashData.enemyFinalPower}");

        if (clashData.playerFinalPower > clashData.enemyFinalPower)
        {
            clashData.result = ClashResult.PlayerWin;
            clashData.damageDealt = clashData.playerFinalPower;
        }
        else if (clashData.enemyFinalPower > clashData.playerFinalPower)
        {
            clashData.result = ClashResult.EnemyWin;
            clashData.damageDealt = clashData.enemyFinalPower;
        }
        else
        {
            // 동점 → 피해 없음
            clashData.result = ClashResult.Draw;
            clashData.damageDealt = 0;
        }

        Debug.Log(clashData.ToString());

        // ⑥ 결과 UI 표시
        OnClashResolved?.Invoke(clashData);
        yield return new WaitForSeconds(clashResultDelay);

        // ⑦ 피해 적용 + 공격 애니메이션
        ApplyClashResult(clashData);

        // PlayerBattle 코루틴과 직접 yield 연결 불가 → clashResultDelay 안에 끝난다고 가정
        yield return new WaitForSeconds(clashResultDelay);

        // ⑧ 완료 이벤트 → DeckManager가 구독해서 턴 종료 처리
        _isClashing = false;
        _pendingPlayerCard = null;
        OnClashComplete?.Invoke();

        Debug.Log("[ClashManager] ★ 클래시 완료!");
    }

    // 속도 롤: speedMin~speedMax 범위에서 랜덤
    private int RollSpeed(CardData card)
    {
        if (card == null) return 0;

        int minSpeed = Mathf.Max(1, card.speedMin);
        int maxSpeed = Mathf.Max(minSpeed, card.speedMax);

        // Random.Range(int, int): 두 번째 인자 exclusive → +1 필요
        return Random.Range(minSpeed, maxSpeed + 1);
    }

    // 동전 확률: P(앞면) = 0.5 + (SP비율 × 0.3) — SP 높을수록 앞면 잘 나옴
    private IEnumerator FlipCoins(CardData card, UnitStatus status, List<bool> results, bool isPlayer)
    {
        if (card == null) yield break;

        float headsProbability = 0.5f;
        if (status != null && status.MaxSP > 0)
        {
            float spRatio = (float)status.CurrentSP / status.MaxSP;
            headsProbability = 0.5f + (spRatio * 0.3f);
            // SP가 음수이거나 넘치는 경계 케이스 방어
            headsProbability = Mathf.Clamp(headsProbability, 0.1f, 0.9f);
        }

        string side = isPlayer ? "플레이어" : "적";
        Debug.Log($"[ClashManager] {side} 동전 {card.coinCount}개 굴리기 (앞면 확률: {headsProbability:P0})");

        int coinCount = Mathf.Max(1, card.coinCount);
        for (int i = 0; i < coinCount; i++)
        {
            bool isHeads = Random.value < headsProbability;
            results.Add(isHeads);

            string result = isHeads ? "앞면 ✓" : "뒷면 ✗";
            Debug.Log($"[ClashManager] {side} 동전 {i + 1}/{coinCount}: {result}");

            OnCoinFlipped?.Invoke(isHeads);

            yield return new WaitForSeconds(coinFlipDelay);
        }
    }

    // 위력 = basePower + (앞면 수 × coinPower)
    private int CalculatePower(CardData card, List<bool> coinResults)
    {
        if (card == null) return 0;

        int power = card.basePower;

        foreach (bool isHeads in coinResults)
        {
            if (isHeads)
                power += card.coinPower;
        }

        return Mathf.Max(0, power);
    }

    // 승패에 따른 피해 + 상태이상 + 애니메이션
    private void ApplyClashResult(ClashData data)
    {
        switch (data.result)
        {
            case ClashResult.PlayerWin:
                Debug.Log($"[ClashManager] 플레이어 승리! 적에게 {data.damageDealt} 피해");

                if (enemyStatus != null)
                {
                    int staggerDmg = Mathf.Max(1, data.damageDealt / 2);
                    enemyStatus.TakeDamage(data.damageDealt, staggerDmg);

                    if (data.playerCard != null &&
                        data.playerCard.burnPotency > 0 &&
                        data.playerCard.burnCount > 0)
                    {
                        enemyStatus.ApplyStatusEffect(
                            StatusEffectType.Burn,
                            data.playerCard.burnPotency,
                            data.playerCard.burnCount
                        );
                    }
                }

                if (playerBattle != null && data.playerCard != null)
                    playerBattle.UseCardFromClash(data.playerCard);

                break;

            case ClashResult.EnemyWin:
                Debug.Log($"[ClashManager] 적 승리! 플레이어에게 {data.damageDealt} 피해");

                if (playerStatus != null)
                {
                    int staggerDmg = Mathf.Max(1, data.damageDealt / 2);
                    playerStatus.TakeDamage(data.damageDealt, staggerDmg);

                    // 클래시에서 지면 SP 감소 (림버스 스타일)
                    playerStatus.ChangeSP(-5);
                }

                break;

            case ClashResult.Draw:
                Debug.Log("[ClashManager] 동점! 피해 없음");
                // 동점도 긴장 소모로 양쪽 SP 소량 감소
                playerStatus?.ChangeSP(-1);
                enemyStatus?.ChangeSP(-1);
                break;
        }
    }

    /// <summary>
    /// 적 UnitData 기반으로 기본 스킬을 동적 생성 (폴백용).
    /// </summary>
    public static CardData CreateFallbackEnemyCard(UnitData enemyData)
    {
        if (enemyData == null) return null;

        // ScriptableObject는 런타임에 CreateInstance로 생성 가능
        CardData fallback = ScriptableObject.CreateInstance<CardData>();
        fallback.name = $"{enemyData.unitName}_AutoSkill";
        fallback.basePower  = 4;
        fallback.speedMin   = enemyData.speedMin;
        fallback.speedMax   = enemyData.speedMax;
        fallback.coinCount  = 2;
        fallback.coinPower  = 2;
        fallback.cardType   = CardData.CardType.Attack;
        return fallback;
    }
}
