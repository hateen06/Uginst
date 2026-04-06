using System.Collections.Generic;
using UnityEngine;

public class UnitStatus : MonoBehaviour
{
    [Header("유닛 데이터")]
    [SerializeField] private UnitData unitData;

    private int _currentHP;
    private int _currentSP;
    private int _currentMana;
    private int _currentStagger;
    private bool _isStaggered = false;

    private List<StatusEffect> _statusEffects = new List<StatusEffect>();

    public UnitData Data => unitData;
    public string UnitName => unitData != null ? unitData.unitName : "???";
    public int CurrentHP => _currentHP;
    public int MaxHP => unitData != null ? unitData.maxHP : 1;
    public int CurrentSP => _currentSP;
    public int MaxSP => unitData != null ? unitData.maxSP : 1;
    public int CurrentMana => _currentMana;
    public int MaxMana => unitData != null ? unitData.maxMana : 3;
    public int CurrentStagger => _currentStagger;
    public int MaxStagger => unitData != null ? unitData.maxStagger : 1;
    public bool IsStaggered => _isStaggered;
    public bool IsDead => _currentHP <= 0;
    public IReadOnlyList<StatusEffect> StatusEffects => _statusEffects;

    // 비율 (0~1) — UI 바 채우기용
    public float HPRatio => (float)_currentHP / MaxHP;
    public float SPRatio => (float)_currentSP / MaxSP;
    public float ManaRatio => (float)_currentMana / MaxMana;
    public float StaggerRatio => (float)_currentStagger / MaxStagger;

    public event System.Action<int, int> OnHPChanged;          // (현재, 최대)
    public event System.Action<int, int> OnSPChanged;          // (현재, 최대)
    public event System.Action<int, int> OnManaChanged;        // (현재, 최대)
    public event System.Action<int, int> OnStaggerChanged;     // (현재, 최대)
    public event System.Action OnStaggerBreak;
    public event System.Action OnStaggerRecover;
    public event System.Action OnDeath;
    public event System.Action OnStatusEffectsChanged;

    private void Awake()
    {
        InitializeStats();
    }

    public void InitializeStats()
    {
        if (unitData == null)
        {
            Debug.LogWarning($"[UnitStatus] {gameObject.name}: UnitData가 비어있음!");
            return;
        }

        _currentHP = unitData.maxHP;
        _currentSP = unitData.maxSP;
        _currentMana = unitData.maxMana;
        _currentStagger = 0;
        _isStaggered = false;
        _statusEffects.Clear();

        OnHPChanged?.Invoke(_currentHP, MaxHP);
        OnSPChanged?.Invoke(_currentSP, MaxSP);
        OnManaChanged?.Invoke(_currentMana, MaxMana);
        OnStaggerChanged?.Invoke(_currentStagger, MaxStagger);
    }

    public void TakeDamage(int damage, int staggerDamage = 0)
    {
        if (IsDead) return;

        // 흐트러짐 상태면 피해 1.5배
        int actualDamage = _isStaggered
            ? Mathf.RoundToInt(damage * 1.5f)
            : damage;

        _currentHP = Mathf.Max(0, _currentHP - actualDamage);
        OnHPChanged?.Invoke(_currentHP, MaxHP);

        Debug.Log($"[{UnitName}] 피해 {actualDamage} (원래 {damage}{(_isStaggered ? " ×1.5 흐트러짐" : "")}) → HP {_currentHP}/{MaxHP}");

        if (!_isStaggered && staggerDamage > 0)
        {
            AddStagger(staggerDamage);
        }

        if (IsDead)
        {
            Debug.Log($"[{UnitName}] ★ 사망!");
            OnDeath?.Invoke();
        }
    }

    public void AddStagger(int amount)
    {
        if (_isStaggered || IsDead) return;

        _currentStagger = Mathf.Min(_currentStagger + amount, MaxStagger);
        OnStaggerChanged?.Invoke(_currentStagger, MaxStagger);

        Debug.Log($"[{UnitName}] 흐트러짐 +{amount} → {_currentStagger}/{MaxStagger}");

        if (_currentStagger >= MaxStagger)
        {
            TriggerStagger();
        }
    }

    private void TriggerStagger()
    {
        _isStaggered = true;
        Debug.Log($"[{UnitName}] ★★ 흐트러짐 발생! 행동 불가 + 피해 1.5배 ★★");
        OnStaggerBreak?.Invoke();
    }

    /// <summary>
    /// 흐트러짐에서 복귀 (보통 1턴 후 호출)
    /// </summary>
    public void RecoverFromStagger()
    {
        if (!_isStaggered) return;

        _isStaggered = false;
        _currentStagger = 0;
        OnStaggerChanged?.Invoke(_currentStagger, MaxStagger);
        OnStaggerRecover?.Invoke();

        Debug.Log($"[{UnitName}] 흐트러짐 복귀. Stagger 리셋.");
    }

    public void Heal(int amount)
    {
        if (IsDead) return;
        _currentHP = Mathf.Min(_currentHP + amount, MaxHP);
        OnHPChanged?.Invoke(_currentHP, MaxHP);
    }

    public void ChangeSP(int amount)
    {
        _currentSP = Mathf.Clamp(_currentSP + amount, 0, MaxSP);
        OnSPChanged?.Invoke(_currentSP, MaxSP);

        if (_currentSP <= 0)
            Debug.Log($"[{UnitName}] ★ 패닉 상태! SP = 0");
    }

    /// <summary>
    /// 마나 소모. 성공하면 true, 마나 부족하면 false.
    /// </summary>
    public bool SpendMana(int amount)
    {
        if (_currentMana < amount)
        {
            Debug.Log($"[{UnitName}] 마나 부족! {_currentMana}/{amount} 필요");
            return false;
        }

        _currentMana -= amount;
        OnManaChanged?.Invoke(_currentMana, MaxMana);
        Debug.Log($"[{UnitName}] 마나 -{amount} → {_currentMana}/{MaxMana}");
        return true;
    }

    /// <summary>
    /// 턴 시작 시 마나 풀 충전.
    /// </summary>
    public void ResetMana()
    {
        _currentMana = MaxMana;
        OnManaChanged?.Invoke(_currentMana, MaxMana);
    }

    /// <summary>
    /// 턴 종료 시 SP 1 회복.
    /// </summary>
    public void OnTurnEnd()
    {
        ChangeSP(1);
        Debug.Log($"[{UnitName}] 턴 종료: SP +1 → {_currentSP}/{MaxSP}");
    }

    /// <summary>
    /// 턴 시작 시 처리 — 상태이상 발동 → 마나 리셋 → 흐트러짐 복귀.
    /// 상태이상을 마나 리셋보다 먼저 처리 (화상으로 사망 가능).
    /// </summary>
    public void OnTurnStart()
    {
        // ① 상태이상 발동 (화상 데미지 등)
        ProcessStatusEffects();

        // ② 마나 풀 충전
        ResetMana();

        // ③ 흐트러짐 상태였으면 1턴 후 복귀
        if (_isStaggered)
        {
            RecoverFromStagger();
        }
    }

    /// <summary>
    /// 상태이상 부여.
    /// 이미 같은 타입이 있으면 합산(Stack), 없으면 새로 추가.
    /// </summary>
    public void ApplyStatusEffect(StatusEffectType type, int potency, int count)
    {
        if (IsDead || potency <= 0 || count <= 0) return;

        StatusEffect existing = _statusEffects.Find(e => e.type == type);

        if (existing != null)
        {
            existing.Stack(potency, count);
            Debug.Log($"[{UnitName}] {type} 중첩! 위력 {existing.potency}, 횟수 {existing.count}");
        }
        else
        {
            _statusEffects.Add(new StatusEffect(type, potency, count));
            Debug.Log($"[{UnitName}] {type} 부여! 위력 {potency}, 횟수 {count}");
        }

        OnStatusEffectsChanged?.Invoke();
    }

    /// <summary>
    /// 턴 시작 시 모든 상태이상을 발동시킨다.
    /// 만료된 상태이상은 자동 제거.
    /// </summary>
    private void ProcessStatusEffects()
    {
        if (_statusEffects.Count == 0) return;

        foreach (var effect in _statusEffects)
        {
            int damage = effect.Tick();

            if (damage > 0)
            {
                // 화상 데미지는 흐트러짐 1.5배 보너스 없이 HP 직접 감소 (림버스 규칙)
                _currentHP = Mathf.Max(0, _currentHP - damage);
                OnHPChanged?.Invoke(_currentHP, MaxHP);

                Debug.Log($"[{UnitName}] 🔥 {effect.type} 데미지 {damage}! → HP {_currentHP}/{MaxHP} (남은: 위력{effect.potency} 횟수{effect.count})");

                if (IsDead)
                {
                    Debug.Log($"[{UnitName}] ★ {effect.type}으로 사망!");
                    OnDeath?.Invoke();
                    return;
                }
            }
        }

        int removed = _statusEffects.RemoveAll(e => e.IsExpired);
        if (removed > 0)
        {
            Debug.Log($"[{UnitName}] 상태이상 {removed}건 해제");
        }

        OnStatusEffectsChanged?.Invoke();
    }

    /// <summary>
    /// 특정 타입의 상태이상 조회. 없으면 null.
    /// UI에서 화상 아이콘 표시할 때 사용.
    /// </summary>
    public StatusEffect GetStatusEffect(StatusEffectType type)
    {
        return _statusEffects.Find(e => e.type == type);
    }

    /// <summary>
    /// 해당 타입의 상태이상이 있는지 확인.
    /// </summary>
    public bool HasStatusEffect(StatusEffectType type)
    {
        return _statusEffects.Exists(e => e.type == type && !e.IsExpired);
    }
}
