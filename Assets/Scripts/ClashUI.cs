using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ClashUI : MonoBehaviour
{
    [Header("패널")]
    [SerializeField] private GameObject clashPanel;
    [SerializeField] private CanvasGroup panelCanvasGroup;  // 페이드인/아웃용

    [Header("플레이어 사이드 (왼쪽)")]
    [SerializeField] private Image playerCardImage;
    [SerializeField] private TextMeshProUGUI playerCardNameText;
    [SerializeField] private TextMeshProUGUI playerSpeedText;
    [SerializeField] private TextMeshProUGUI playerPowerText;
    [SerializeField] private Transform playerCoinContainer;

    [Header("적 사이드 (오른쪽)")]
    [SerializeField] private Image enemyCardImage;
    [SerializeField] private TextMeshProUGUI enemyCardNameText;
    [SerializeField] private TextMeshProUGUI enemySpeedText;
    [SerializeField] private TextMeshProUGUI enemyPowerText;
    [SerializeField] private Transform enemyCoinContainer;

    [Header("가운데 / 결과")]
    [SerializeField] private TextMeshProUGUI vsText;
    [SerializeField] private TextMeshProUGUI resultText;
    [SerializeField] private GameObject playerWinHighlight;
    [SerializeField] private GameObject enemyWinHighlight;

    [Header("동전 프리팹")]
    [SerializeField] private GameObject coinSlotPrefab;
    // 없으면 기본 Image로 대체

    [Header("색상")]
    [SerializeField] private Color headsColor = new Color(1f, 0.85f, 0.2f);    // 앞면: 황금색
    [SerializeField] private Color tailsColor = new Color(0.5f, 0.5f, 0.5f);   // 뒷면: 회색
    [SerializeField] private Color winColor   = new Color(1f, 0.9f, 0.2f);
    [SerializeField] private Color loseColor  = new Color(0.4f, 0.4f, 0.4f);

    [Header("애니메이션 타이밍")]
    [SerializeField] private float panelFadeSpeed  = 3f;
    [SerializeField] private float coinFlipDuration = 0.3f;
    [SerializeField] private float powerCountUpSpeed = 20f;

    private ClashManager _clashManager;
    private ClashData _currentClashData;

    // 동적 생성 동전 슬롯 — 다음 클래시 전에 정리
    private List<GameObject> _playerCoinSlots = new List<GameObject>();
    private List<GameObject> _enemyCoinSlots  = new List<GameObject>();

    // 위력 카운트업 연출용
    private float _displayedPlayerPower = 0f;
    private float _displayedEnemyPower  = 0f;
    private int _targetPlayerPower = 0;
    private int _targetEnemyPower  = 0;
    private bool _isCountingUp = false;

    private void Awake()
    {
        if (clashPanel != null)
            clashPanel.SetActive(false);

        if (panelCanvasGroup != null)
            panelCanvasGroup.alpha = 0f;
    }

    private void OnEnable()
    {
        _clashManager = FindFirstObjectByType<ClashManager>();
        if (_clashManager != null)
        {
            _clashManager.OnClashStarted  += OnClashStarted;
            _clashManager.OnClashResolved += OnClashResolved;
        }
        else
        {
            Debug.LogWarning("[ClashUI] ClashManager를 찾지 못했음!");
        }
    }

    private void OnDisable()
    {
        if (_clashManager != null)
        {
            _clashManager.OnClashStarted  -= OnClashStarted;
            _clashManager.OnClashResolved -= OnClashResolved;
        }
    }

    // 위력 숫자 카운트업 — Update에서 MoveTowards로 처리 (코루틴보다 단순)
    private void Update()
    {
        if (!_isCountingUp) return;

        _displayedPlayerPower = Mathf.MoveTowards(
            _displayedPlayerPower, _targetPlayerPower, powerCountUpSpeed * Time.deltaTime);
        _displayedEnemyPower = Mathf.MoveTowards(
            _displayedEnemyPower, _targetEnemyPower, powerCountUpSpeed * Time.deltaTime);

        if (playerPowerText != null)
            playerPowerText.text = ((int)_displayedPlayerPower).ToString();
        if (enemyPowerText != null)
            enemyPowerText.text = ((int)_displayedEnemyPower).ToString();

        bool playerDone = Mathf.Approximately(_displayedPlayerPower, _targetPlayerPower);
        bool enemyDone  = Mathf.Approximately(_displayedEnemyPower,  _targetEnemyPower);
        if (playerDone && enemyDone)
            _isCountingUp = false;
    }

    private void OnClashStarted(ClashData data)
    {
        _currentClashData = data;
        StartCoroutine(ShowClashOpenRoutine(data));
    }

    private IEnumerator ShowClashOpenRoutine(ClashData data)
    {
        // ① 패널 활성화 + 페이드인
        if (clashPanel != null)
            clashPanel.SetActive(true);

        yield return StartCoroutine(FadePanel(0f, 1f));

        // ② VS 텍스트
        if (vsText != null)
        {
            vsText.gameObject.SetActive(true);
            vsText.text = "VS";
        }

        // ③ 속도 표시
        if (playerSpeedText != null)
            playerSpeedText.text = $"SPD: {data.playerSpeedRoll}";
        if (enemySpeedText != null)
            enemySpeedText.text = $"SPD: {data.enemySpeedRoll}";

        // ④ 카드 이미지 & 이름
        SetupCardSide(
            data.playerCard,
            playerCardImage, playerCardNameText,
            playerPowerText, playerCoinContainer
        );
        SetupCardSide(
            data.enemyCard,
            enemyCardImage, enemyCardNameText,
            enemyPowerText, enemyCoinContainer
        );

        // ⑤ 동전 슬롯 미리 생성 (아직 회색)
        CreateCoinSlots(data.playerCard, playerCoinContainer, _playerCoinSlots);
        CreateCoinSlots(data.enemyCard,  enemyCoinContainer,  _enemyCoinSlots);

        // 초기 위력 표시 (basePower만, 동전 미반영)
        _displayedPlayerPower = data.playerCard  != null ? data.playerCard.basePower  : 0;
        _displayedEnemyPower  = data.enemyCard   != null ? data.enemyCard.basePower   : 0;
        _targetPlayerPower    = (int)_displayedPlayerPower;
        _targetEnemyPower     = (int)_displayedEnemyPower;

        if (playerPowerText != null)
            playerPowerText.text = _targetPlayerPower.ToString();
        if (enemyPowerText != null)
            enemyPowerText.text = _targetEnemyPower.ToString();

        // ⑥ 결과 텍스트 초기화
        if (resultText != null)
        {
            resultText.gameObject.SetActive(false);
            resultText.text = "";
        }

        if (playerWinHighlight != null) playerWinHighlight.SetActive(false);
        if (enemyWinHighlight  != null) enemyWinHighlight.SetActive(false);

        // ⑦ 동전 뒤집기 애니메이션
        // ClashManager 코루틴이 병렬로 results를 채우므로, 0.05초 폴링으로 대기
        yield return StartCoroutine(AnimateCoinFlips(data));
    }

    private void SetupCardSide(
        CardData card,
        Image cardImg, TextMeshProUGUI nameText,
        TextMeshProUGUI powerText, Transform coinContainer)
    {
        if (card == null)
        {
            if (nameText  != null) nameText.text  = "???";
            if (powerText != null) powerText.text = "0";
            return;
        }

        if (cardImg != null)
        {
            cardImg.gameObject.SetActive(true);
            if (card.cardImage != null)
                cardImg.sprite = card.cardImage;
            cardImg.color = Color.white;
        }

        if (nameText != null)
            nameText.text = card.cardName;

        if (powerText != null)
            powerText.text = card.basePower.ToString();
    }

    // 카드마다 coinCount가 다르므로 슬롯 동적 생성
    private void CreateCoinSlots(CardData card, Transform container, List<GameObject> slotList)
    {
        foreach (var slot in slotList)
        {
            if (slot != null) Destroy(slot);
        }
        slotList.Clear();

        if (card == null || container == null) return;

        int count = Mathf.Max(1, card.coinCount);
        for (int i = 0; i < count; i++)
        {
            GameObject slotObj;

            if (coinSlotPrefab != null)
            {
                slotObj = Instantiate(coinSlotPrefab, container);
            }
            else
            {
                // 프리팹 없으면 기본 Image로 대체
                slotObj = new GameObject($"CoinSlot_{i}", typeof(Image));
                slotObj.transform.SetParent(container, false);

                RectTransform rt = slotObj.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(40f, 40f);

                Image img = slotObj.GetComponent<Image>();
                img.color = tailsColor;
            }

            slotList.Add(slotObj);
        }
    }

    // ClashManager 코루틴과 독립 실행 — 0.05초 폴링으로 결과 대기 후 슬롯 애니메이션
    private IEnumerator AnimateCoinFlips(ClashData data)
    {
        int playerCoinCount = data.playerCard != null ? Mathf.Max(1, data.playerCard.coinCount) : 1;
        int enemyCoinCount  = data.enemyCard  != null ? Mathf.Max(1, data.enemyCard.coinCount)  : 1;

        // 플레이어 동전
        for (int i = 0; i < playerCoinCount; i++)
        {
            float waitTime = 0f;
            while (data.playerCoinResults.Count <= i && waitTime < 3f)
            {
                yield return new WaitForSeconds(0.05f);
                waitTime += 0.05f;
            }

            if (data.playerCoinResults.Count > i)
            {
                bool isHeads = data.playerCoinResults[i];
                yield return StartCoroutine(FlipCoinSlotAnim(
                    _playerCoinSlots, i, isHeads));

                if (isHeads && data.playerCard != null)
                {
                    _targetPlayerPower += data.playerCard.coinPower;
                    _isCountingUp = true;
                }
            }
        }

        yield return new WaitForSeconds(0.3f);

        // 적 동전
        for (int i = 0; i < enemyCoinCount; i++)
        {
            float waitTime = 0f;
            while (data.enemyCoinResults.Count <= i && waitTime < 3f)
            {
                yield return new WaitForSeconds(0.05f);
                waitTime += 0.05f;
            }

            if (data.enemyCoinResults.Count > i)
            {
                bool isHeads = data.enemyCoinResults[i];
                yield return StartCoroutine(FlipCoinSlotAnim(
                    _enemyCoinSlots, i, isHeads));

                if (isHeads && data.enemyCard != null)
                {
                    _targetEnemyPower += data.enemyCard.coinPower;
                    _isCountingUp = true;
                }
            }
        }

        yield return new WaitForSeconds(0.5f);
    }

    // 동전 뒤집기 연출: X스케일 찌그러뜨리기 → 색 변경 → 복원
    private IEnumerator FlipCoinSlotAnim(List<GameObject> slots, int index, bool isHeads)
    {
        if (index >= slots.Count || slots[index] == null) yield break;

        GameObject slot = slots[index];
        RectTransform rt = slot.GetComponent<RectTransform>();

        float elapsed = 0f;
        float halfDuration = coinFlipDuration * 0.5f;

        // ① 찌그러뜨리기 (X: 1→0)
        while (elapsed < halfDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / halfDuration;
            if (rt != null)
                rt.localScale = new Vector3(1f - t, 1f, 1f);
            yield return null;
        }

        // ② 색상 변경 (찌그러진 상태에서 교체 = 뒤집히는 느낌)
        Image img = slot.GetComponent<Image>();
        if (img != null)
            img.color = isHeads ? headsColor : tailsColor;

        TextMeshProUGUI coinText = slot.GetComponentInChildren<TextMeshProUGUI>();
        if (coinText != null)
            coinText.text = isHeads ? "✓" : "✗";

        // ③ 복원 (X: 0→1)
        elapsed = 0f;
        while (elapsed < halfDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / halfDuration;
            if (rt != null)
                rt.localScale = new Vector3(t, 1f, 1f);
            yield return null;
        }

        if (rt != null)
            rt.localScale = Vector3.one;

        if (isHeads)
            yield return StartCoroutine(BounceEffect(rt));
    }

    // 앞면 동전 강조 bounce 효과
    private IEnumerator BounceEffect(RectTransform rt)
    {
        if (rt == null) yield break;

        float elapsed = 0f;
        float duration = 0.2f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            // sin 곡선으로 위로 갔다 내려오는 효과
            float offsetY = Mathf.Sin(t * Mathf.PI) * 10f;
            rt.localPosition += new Vector3(0f, offsetY * Time.deltaTime * 60f, 0f);
            yield return null;
        }
    }

    private void OnClashResolved(ClashData data)
    {
        StartCoroutine(ShowClashResultRoutine(data));
    }

    private IEnumerator ShowClashResultRoutine(ClashData data)
    {
        yield return new WaitUntil(() => !_isCountingUp);

        // ① 최종 위력 확정
        if (playerPowerText != null)
            playerPowerText.text = data.playerFinalPower.ToString();
        if (enemyPowerText != null)
            enemyPowerText.text = data.enemyFinalPower.ToString();

        yield return new WaitForSeconds(0.3f);

        // ② 승패 하이라이트
        switch (data.result)
        {
            case ClashResult.PlayerWin:
                ShowWinLoseTint(playerCardImage, winColor);
                ShowWinLoseTint(enemyCardImage,  loseColor);
                if (playerWinHighlight != null) playerWinHighlight.SetActive(true);
                ShowResultText("승리!", winColor);
                break;

            case ClashResult.EnemyWin:
                ShowWinLoseTint(playerCardImage, loseColor);
                ShowWinLoseTint(enemyCardImage,  winColor);
                if (enemyWinHighlight != null) enemyWinHighlight.SetActive(true);
                ShowResultText("패배...", loseColor);
                break;

            case ClashResult.Draw:
                ShowResultText("동점!", Color.white);
                break;
        }

        yield return new WaitForSeconds(1.5f);

        // ③ 패널 닫기
        yield return StartCoroutine(FadePanel(1f, 0f));
        if (clashPanel != null)
            clashPanel.SetActive(false);

        // ④ 동전 슬롯 정리
        CleanupCoinSlots();

        Debug.Log("[ClashUI] 클래시 패널 닫힘");
    }

    private void ShowResultText(string message, Color color)
    {
        if (resultText == null) return;

        resultText.gameObject.SetActive(true);
        resultText.text    = message;
        resultText.color   = color;

        // 팡 효과 (작→큰)
        StartCoroutine(PopTextAnim(resultText.transform));
    }

    private IEnumerator PopTextAnim(Transform target)
    {
        if (target == null) yield break;

        target.localScale = Vector3.zero;
        float elapsed = 0f;
        float duration = 0.3f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            // overshoot 곡선으로 탄성 느낌
            float scale = Mathf.Sin(t * Mathf.PI * 0.5f) * 1.15f;
            target.localScale = Vector3.one * Mathf.Clamp(scale, 0f, 1.15f);
            yield return null;
        }

        target.localScale = Vector3.one;
    }

    private void ShowWinLoseTint(Image img, Color targetColor)
    {
        if (img == null) return;
        img.color = targetColor;
    }

    private IEnumerator FadePanel(float from, float to)
    {
        if (panelCanvasGroup == null) yield break;

        panelCanvasGroup.alpha = from;
        float elapsed = 0f;
        float duration = Mathf.Abs(to - from) / panelFadeSpeed;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            panelCanvasGroup.alpha = Mathf.Lerp(from, to, elapsed / duration);
            yield return null;
        }

        panelCanvasGroup.alpha = to;
    }

    private void CleanupCoinSlots()
    {
        foreach (var slot in _playerCoinSlots)
            if (slot != null) Destroy(slot);
        _playerCoinSlots.Clear();

        foreach (var slot in _enemyCoinSlots)
            if (slot != null) Destroy(slot);
        _enemyCoinSlots.Clear();
    }

    /// <summary>
    /// 게임 종료 등 강제 패널 닫기.
    /// </summary>
    public void ForceClose()
    {
        StopAllCoroutines();
        CleanupCoinSlots();
        if (clashPanel != null) clashPanel.SetActive(false);
        if (panelCanvasGroup != null) panelCanvasGroup.alpha = 0f;
    }
}
