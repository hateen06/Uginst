using UnityEngine;

[CreateAssetMenu(fileName = "NewUnit", menuName = "Uginst/Unit Data")]
public class UnitData : ScriptableObject
{
    [Header("기본 정보")]
    public string unitName;

    [Header("체력")]
    public int maxHP = 100;

    [Header("마나")]
    public int maxMana = 3;

    [Header("정신력 (SP)")]
    public int maxSP = 100;

    [Header("흐트러짐 (Stagger)")]
    public int maxStagger = 30;

    // SP 0 이하 → 패닉, SP max → 절대 상태
    // Stagger max → 흐트러짐: 행동 불가 + 피해 1.5배, 1턴 후 리셋

    [Header("클래시 속도 (기본값)")]
    [Tooltip("이 유닛의 기본 속도 최솟값. 스킬 카드에 override 가능.")]
    public int speedMin = 3;
    [Tooltip("이 유닛의 기본 속도 최댓값.")]
    public int speedMax = 6;
}
