using System.Collections;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(Animator))]
public class PlayerBattle : MonoBehaviour
{
    [Header("이펙트")]
    [SerializeField] private Transform effectSpawnPoint;

    [Header("전투 수치")]
    [SerializeField] private float attackMoveDistance = 1.5f;
    [SerializeField] private float attackMoveSpeed = 8f;
    [SerializeField] private float returnSpeed = 5f;

    [Header("Animation Event (선택)")]
    [Tooltip("true면 Animation Event 콜백 대기. false면 WaitForSeconds 폴백 사용.")]
    [SerializeField] private bool useAnimationEvents = false;

    private Animator _animator;
    private SpriteRenderer _spriteRenderer;
    private Vector3 _originPosition;
    private bool _isBusy = false;

    // Animation Event 콜백 신호 플래그
    private bool _hitEventFired = false;
    private bool _endEventFired = false;

    // 현재 처리 중인 카드 (Animation Event가 접근)
    private CardData _pendingCard = null;
    private bool _pendingApplyDamage = false;

    private void Awake()
    {
        _animator = GetComponent<Animator>();
        _spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Start()
    {
        _originPosition = transform.position;
    }

    public bool IsBusy => _isBusy;

    // ─── Animation Event 콜백 (Animator 클립에서 직접 호출) ───────────────────

    /// <summary>
    /// 공격 클립의 히트 프레임에 Animation Event로 연결.
    /// 이펙트를 스폰하고, 필요하면 피해를 적용한다.
    /// </summary>
    public void OnAttackHit()
    {
        if (_pendingCard == null) return;

        SpawnEffect(_pendingCard);

        if (_pendingApplyDamage)
            ApplyDamageToEnemy(_pendingCard);

        _hitEventFired = true;
    }

    /// <summary>
    /// 공격 클립의 마지막 프레임에 Animation Event로 연결.
    /// 복귀 이동을 시작하는 신호.
    /// </summary>
    public void OnAttackEnd()
    {
        _endEventFired = true;
    }

    // ─── Public API ──────────────────────────────────────────────────────────

    /// [레거시] 클래시 없이 직접 사용 (CardSelector, 테스트용).
    public void UseCard(CardData card)
    {
        if (_isBusy) return;

        switch (card.cardType)
        {
            case CardData.CardType.Attack:
                StartCoroutine(AttackSequence(card));
                break;

            case CardData.CardType.Defense:
                StartCoroutine(DefenseSequence(card));
                break;
        }
    }

    /// [클래시 결과] 클래시에서 이겼을 때 ClashManager가 호출.
    /// 피해는 ClashManager가 이미 적용했으므로 애니메이션만 재생.
    public void UseCardFromClash(CardData card)
    {
        if (_isBusy || card == null) return;

        Debug.Log($"[PlayerBattle] 클래시 승리 연출: {card.cardName}");

        switch (card.cardType)
        {
            case CardData.CardType.Attack:
                StartCoroutine(AttackAnimationOnly(card));
                break;

            case CardData.CardType.Defense:
                StartCoroutine(DefenseSequence(card));
                break;
        }
    }

    // ─── Coroutines ──────────────────────────────────────────────────────────

    // 클래시 승리 공격 애니메이션 — 피해 없이 모션과 이펙트만 재생
    private IEnumerator AttackAnimationOnly(CardData card)
    {
        _isBusy = true;
        _pendingCard = card;
        _pendingApplyDamage = false;

        Vector3 attackPosition = _originPosition + Vector3.right * attackMoveDistance;
        yield return StartCoroutine(MoveToPosition(attackPosition, attackMoveSpeed));

        _animator.SetTrigger("attack");

        if (useAnimationEvents)
        {
            _hitEventFired = false;
            _endEventFired = false;

            // OnAttackHit() 대기 (최대 2초 폴백)
            float timeout = 2f;
            while (!_hitEventFired && timeout > 0f)
            {
                timeout -= Time.deltaTime;
                yield return null;
            }

            // OnAttackEnd() 대기
            timeout = 2f;
            while (!_endEventFired && timeout > 0f)
            {
                timeout -= Time.deltaTime;
                yield return null;
            }
        }
        else
        {
            yield return new WaitForSeconds(0.15f);
            SpawnEffect(card);
            yield return new WaitForSeconds(0.3f);
        }

        yield return StartCoroutine(MoveToPosition(_originPosition, returnSpeed));

        _pendingCard = null;
        _isBusy = false;
    }

    // 공격 시퀀스: 전진 → 애니메이션 → 이펙트 + 피해 → 복귀
    private IEnumerator AttackSequence(CardData card)
    {
        _isBusy = true;
        _pendingCard = card;
        _pendingApplyDamage = true;

        Vector3 attackPosition = _originPosition + Vector3.right * attackMoveDistance;
        yield return StartCoroutine(MoveToPosition(attackPosition, attackMoveSpeed));

        _animator.SetTrigger("attack");

        if (useAnimationEvents)
        {
            _hitEventFired = false;
            _endEventFired = false;

            // OnAttackHit() 대기 (최대 2초 폴백)
            float timeout = 2f;
            while (!_hitEventFired && timeout > 0f)
            {
                timeout -= Time.deltaTime;
                yield return null;
            }

            // 이벤트 미발동 시 폴백
            if (!_hitEventFired)
            {
                SpawnEffect(card);
                ApplyDamageToEnemy(card);
            }

            // OnAttackEnd() 대기
            timeout = 2f;
            while (!_endEventFired && timeout > 0f)
            {
                timeout -= Time.deltaTime;
                yield return null;
            }
        }
        else
        {
            yield return new WaitForSeconds(0.15f);
            SpawnEffect(card);
            ApplyDamageToEnemy(card);
            yield return new WaitForSeconds(0.3f);
        }

        yield return StartCoroutine(MoveToPosition(_originPosition, returnSpeed));

        _pendingCard = null;
        _isBusy = false;
    }

    // 방어 시퀀스: 가드 애니메이션 → 파란 틴트 → 이펙트 → 원래 색 복구
    private IEnumerator DefenseSequence(CardData card)
    {
        _isBusy = true;

        _animator.SetTrigger("guard");
        _spriteRenderer.color = new Color(0.6f, 0.8f, 1f);

        SpawnEffect(card);

        // 가드 애니메이션 6프레임 / 10fps = 0.6초
        yield return new WaitForSeconds(0.6f);

        _spriteRenderer.color = Color.white;

        _isBusy = false;
    }

    // ─── Helpers ─────────────────────────────────────────────────────────────

    private void ApplyDamageToEnemy(CardData card)
    {
        var enemyGO = GameObject.Find("Idle_0");
        if (enemyGO == null) return;

        var enemyStatus = enemyGO.GetComponent<UnitStatus>();
        if (enemyStatus == null) return;

        int staggerDmg = Mathf.Max(1, card.basePower / 2);
        enemyStatus.TakeDamage(card.basePower, staggerDmg);

        if (card.burnPotency > 0 && card.burnCount > 0)
        {
            enemyStatus.ApplyStatusEffect(
                StatusEffectType.Burn,
                card.burnPotency,
                card.burnCount
            );
        }
    }

    private void SpawnEffect(CardData card)
    {
        if (CardPool.Instance == null) return;

        Vector3 spawnPos = effectSpawnPoint != null
            ? effectSpawnPoint.position
            : transform.position + Vector3.right * 0.5f;

        CardPool.Instance.GetSlash(spawnPos, Quaternion.identity);
    }

    // MoveTowards로 매 프레임 이동 — Transform 직접 이동 (물리 없음)
    private IEnumerator MoveToPosition(Vector3 target, float speed)
    {
        while (Vector3.Distance(transform.position, target) > 0.01f)
        {
            transform.position = Vector3.MoveTowards(
                transform.position,
                target,
                speed * Time.deltaTime
            );
            yield return null;
        }

        transform.position = target;
    }
}
