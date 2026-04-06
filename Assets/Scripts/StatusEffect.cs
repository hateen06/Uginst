using UnityEngine;

/// <summary>
/// 상태이상 종류. 나중에 출혈, 진동, 파열 등 추가 예정.
/// </summary>
public enum StatusEffectType
{
    Burn,       // 화상: 턴 시작 시 위력만큼 HP 데미지
    // Bleed,   // 출혈: 공격 시 추가 데미지 (나중에)
    // Tremor,  // 진동: 흐트러짐 증폭 (나중에)
    // Rupture, // 파열: 받는 피해 증가 (나중에)
}

[System.Serializable]
public class StatusEffect
{
    public StatusEffectType type;
    public int potency;  // 위력 (데미지 or 효과 강도)
    public int count;    // 남은 횟수

    public StatusEffect(StatusEffectType type, int potency, int count)
    {
        this.type = type;
        this.potency = potency;
        this.count = count;
    }

    /// <summary>
    /// 위력 또는 횟수가 0 이하면 소멸.
    /// </summary>
    public bool IsExpired => potency <= 0 || count <= 0;

    /// <summary>
    /// 동일 타입 중첩 시 위력/횟수를 합산한다.
    /// </summary>
    public void Stack(int addPotency, int addCount)
    {
        potency += addPotency;
        count += addCount;
    }

    /// <summary>
    /// 턴 시작 시 호출. 효과를 발동하고 위력/횟수를 감소시킨다.
    /// 반환값: 이번 틱에서 적용할 데미지 (화상의 경우).
    /// 발동 순서: 위력만큼 데미지 → 횟수 -1 → 위력 -1
    /// </summary>
    public int Tick()
    {
        if (IsExpired) return 0;

        int damage = 0;

        switch (type)
        {
            case StatusEffectType.Burn:
                damage = potency;
                break;
        }

        count--;
        potency--;

        return damage;
    }
}
