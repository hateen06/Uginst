using System.Collections;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(Animator))]
public class PlayerBattle : MonoBehaviour
{
    [Header("이펙트")]
    [SerializeField] private GameObject slashEffectPrefab;
    [SerializeField] private Transform effectSpawnPoint;

    [Header("전투 수치")]
    [SerializeField] private float attackMoveDistance = 1.5f;
    [SerializeField] private float attackMoveSpeed = 8f;
    [SerializeField] private float returnSpeed = 5f;

    private Animator _animator;
    private SpriteRenderer _spriteRenderer;
    private Vector3 _originPosition;
    private bool _isBusy = false;

    private void Awake()
    {
        _animator = GetComponent<Animator>();
        _spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Start()
    {
        _originPosition = transform.position;
    }

    /// <summary>
    /// 카드를 사용한다. CardData를 받아서 타입에 따라 행동.
    /// [레거시] 클래시 없이 직접 사용 (CardSelector, 테스트용).
    /// 클래시 시스템에서는 UseCardFromClash()를 사용.
    /// </summary>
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

    /// <summary>
    /// [클래시 결과] 클래시에서 이겼을 때 ClashManager가 호출.
    /// 피해는 ClashManager가 이미 적용했으므로, 여기서는 애니메이션만 재생.
    /// UseCard()와 분리한 이유: UseCard는 내부에서 적 HP를 깎아서 피해가 2번 들어감.
    /// </summary>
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

    /// <summary>
    /// 현재 행동 중인지 외부에서 확인 (ClashManager가 중복 방지에 사용).
    /// </summary>
    public bool IsBusy => _isBusy;

    // 클래시 승리 공격 애니메이션 — 피해 없이 모션과 이펙트만 재생
    private IEnumerator AttackAnimationOnly(CardData card)
    {
        _isBusy = true;

        Vector3 attackPosition = _originPosition + Vector3.right * attackMoveDistance;
        yield return StartCoroutine(MoveToPosition(attackPosition, attackMoveSpeed));

        _animator.SetTrigger("attack");

        yield return new WaitForSeconds(0.15f);
        SpawnEffect(card);
        // 피해는 ClashManager.ApplyClashResult()에서 이미 적용됨

        yield return new WaitForSeconds(0.3f);

        yield return StartCoroutine(MoveToPosition(_originPosition, returnSpeed));

        _isBusy = false;
    }

    // 공격 시퀀스: 전진 → 애니메이션 → 이펙트 + 피해 → 복귀
    private IEnumerator AttackSequence(CardData card)
    {
        _isBusy = true;

        Vector3 attackPosition = _originPosition + Vector3.right * attackMoveDistance;
        yield return StartCoroutine(MoveToPosition(attackPosition, attackMoveSpeed));

        // SetTrigger: 한 번 발동 후 자동으로 꺼짐 (SetBool과 달리 수동 해제 불필요)
        _animator.SetTrigger("attack");

        yield return new WaitForSeconds(0.15f);
        SpawnEffect(card);

        var enemyGO = GameObject.Find("Idle_0");
        if (enemyGO != null)
        {
            var enemyStatus = enemyGO.GetComponent<UnitStatus>();
            if (enemyStatus != null)
            {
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
        }

        yield return new WaitForSeconds(0.3f);

        yield return StartCoroutine(MoveToPosition(_originPosition, returnSpeed));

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

    private void SpawnEffect(CardData card)
    {
        GameObject prefab = slashEffectPrefab;

        if (prefab == null) return;

        Vector3 spawnPos = effectSpawnPoint != null
            ? effectSpawnPoint.position
            : transform.position + Vector3.right * 0.5f;

        GameObject effect = Instantiate(prefab, spawnPos, Quaternion.identity);
        Destroy(effect, 1f);
    }

    // MoveTowards로 매 프레임 이동 — Transform 직접 이동이라 물리 없음 (전투 연출에 적합)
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
