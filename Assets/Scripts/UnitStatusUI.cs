using UnityEngine;
using UnityEngine.UI;

public class UnitStatusUI : MonoBehaviour
{
    [Header("대상 유닛")]
    [SerializeField] private UnitStatus unit;

    [Header("바 Fill Image")]
    [SerializeField] private Image hpFill;
    [SerializeField] private Image hpDamageFill;    // HP 데미지 잔상 (더 느리게 줄어듦)
    [SerializeField] private Image spFill;
    [SerializeField] private Image manaFill;
    [SerializeField] private Image staggerFill;

    [Header("텍스트")]
    [SerializeField] private TMPro.TextMeshProUGUI nameText;
    [SerializeField] private TMPro.TextMeshProUGUI hpText;
    [SerializeField] private TMPro.TextMeshProUGUI spText;
    [SerializeField] private TMPro.TextMeshProUGUI manaText;
    [SerializeField] private TMPro.TextMeshProUGUI staggerText;

    [Header("흐트러짐 표시")]
    [SerializeField] private GameObject staggerOverlay;

    [Header("상태이상 표시")]
    [SerializeField] private GameObject burnIcon;
    [SerializeField] private TMPro.TextMeshProUGUI burnText;

    // target과 display를 분리해서 바가 부드럽게 따라가게 함
    private float _hpDisplayValue = 1f;
    private float _hpTargetValue = 1f;
    private float _spDisplayValue = 1f;
    private float _spTargetValue = 1f;
    private float _manaDisplayValue = 1f;
    private float _manaTargetValue = 1f;
    private float _staggerDisplayValue = 0f;
    private float _staggerTargetValue = 0f;

    [SerializeField] private float barLerpSpeed = 5f;

    private void OnEnable()
    {
        if (unit != null)
        {
            unit.OnHPChanged += HandleHPChanged;
            unit.OnSPChanged += HandleSPChanged;
            unit.OnManaChanged += HandleManaChanged;
            unit.OnStaggerChanged += HandleStaggerChanged;
            unit.OnStaggerBreak += HandleStaggerBreak;
            unit.OnStaggerRecover += HandleStaggerRecover;
            unit.OnStatusEffectsChanged += HandleStatusEffectsChanged;
        }
    }

    private void OnDisable()
    {
        if (unit != null)
        {
            unit.OnHPChanged -= HandleHPChanged;
            unit.OnSPChanged -= HandleSPChanged;
            unit.OnManaChanged -= HandleManaChanged;
            unit.OnStaggerChanged -= HandleStaggerChanged;
            unit.OnStaggerBreak -= HandleStaggerBreak;
            unit.OnStaggerRecover -= HandleStaggerRecover;
            unit.OnStatusEffectsChanged -= HandleStatusEffectsChanged;
        }
    }

    private void Start()
    {
        if (unit != null)
        {
            if (nameText != null)
                nameText.text = unit.UnitName;

            _hpDisplayValue = _hpTargetValue = unit.HPRatio;
            _spDisplayValue = _spTargetValue = unit.SPRatio;
            _manaDisplayValue = _manaTargetValue = unit.ManaRatio;
            _staggerDisplayValue = _staggerTargetValue = unit.StaggerRatio;
            RefreshBars();
            RefreshTexts();
            RefreshStatusEffects();
        }
    }

    private void HandleHPChanged(int current, int max)
    {
        _hpTargetValue = (float)current / max;
        RefreshTexts();
    }

    private void HandleSPChanged(int current, int max)
    {
        _spTargetValue = (float)current / max;
        RefreshTexts();
    }

    private void HandleManaChanged(int current, int max)
    {
        _manaTargetValue = (float)current / max;
        RefreshTexts();
    }

    private void HandleStaggerChanged(int current, int max)
    {
        _staggerTargetValue = (float)current / max;
        RefreshTexts();
    }

    private void HandleStaggerBreak()
    {
        if (staggerOverlay != null)
            staggerOverlay.SetActive(true);

        if (staggerFill != null)
            staggerFill.color = new Color(1f, 0.2f, 0.2f);
    }

    private void HandleStaggerRecover()
    {
        if (staggerOverlay != null)
            staggerOverlay.SetActive(false);

        if (staggerFill != null)
            staggerFill.color = new Color(1f, 0.8f, 0.2f);
    }

    private void HandleStatusEffectsChanged()
    {
        RefreshStatusEffects();
    }

    private void Update()
    {
        _hpDisplayValue = Mathf.Lerp(_hpDisplayValue, _hpTargetValue, barLerpSpeed * Time.deltaTime);
        _spDisplayValue = Mathf.Lerp(_spDisplayValue, _spTargetValue, barLerpSpeed * Time.deltaTime);
        _manaDisplayValue = Mathf.Lerp(_manaDisplayValue, _manaTargetValue, barLerpSpeed * Time.deltaTime);
        _staggerDisplayValue = Mathf.Lerp(_staggerDisplayValue, _staggerTargetValue, barLerpSpeed * Time.deltaTime);

        RefreshBars();
    }

    private void RefreshBars()
    {
        if (hpFill != null) hpFill.fillAmount = _hpDisplayValue;
        if (spFill != null) spFill.fillAmount = _spDisplayValue;
        if (manaFill != null) manaFill.fillAmount = _manaDisplayValue;
        if (staggerFill != null) staggerFill.fillAmount = _staggerDisplayValue;

        // 잔상 바는 더 느리게 따라감
        if (hpDamageFill != null)
        {
            float damageTarget = _hpTargetValue;
            float current = hpDamageFill.fillAmount;
            hpDamageFill.fillAmount = Mathf.Lerp(current, damageTarget, barLerpSpeed * 0.3f * Time.deltaTime);
        }
    }

    private void RefreshTexts()
    {
        if (unit == null) return;
        if (hpText != null) hpText.text = $"{unit.CurrentHP}/{unit.MaxHP}";
        if (spText != null) spText.text = $"{unit.CurrentSP}/{unit.MaxSP}";
        if (manaText != null) manaText.text = $"{unit.CurrentMana}/{unit.MaxMana}";
        if (staggerText != null) staggerText.text = $"{unit.CurrentStagger}/{unit.MaxStagger}";
    }

    private void RefreshStatusEffects()
    {
        if (unit == null) return;

        StatusEffect burn = unit.GetStatusEffect(StatusEffectType.Burn);
        bool hasBurn = burn != null && !burn.IsExpired;

        if (burnIcon != null)
            burnIcon.SetActive(hasBurn);

        if (burnText != null)
        {
            if (hasBurn)
                burnText.text = $"🔥 {burn.potency}/{burn.count}";
            else
                burnText.text = "";
        }
    }
}
