using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 클래시 결과 — 한 번의 충돌에서 나온 모든 데이터를 담는다.
/// ClashManager에서 생성 → ClashUI와 PlayerBattle이 읽음.
/// MonoBehaviour가 아닌 이유: 씬 배치 불필요, 단순 데이터 전달용.
/// </summary>
[System.Serializable]
public class ClashData
{
    public CardData playerCard;
    public CardData enemyCard;

    public int playerSpeedRoll;
    public int enemySpeedRoll;

    // true = 앞면(위력 추가), false = 뒷면
    public List<bool> playerCoinResults = new List<bool>();
    public List<bool> enemyCoinResults  = new List<bool>();

    // 클래시 위력 = basePower + (앞면 수 × coinPower)
    public int playerFinalPower;
    public int enemyFinalPower;

    public int PlayerHeadsCount
    {
        get
        {
            int cnt = 0;
            foreach (bool b in playerCoinResults) if (b) cnt++;
            return cnt;
        }
    }

    public int EnemyHeadsCount
    {
        get
        {
            int cnt = 0;
            foreach (bool b in enemyCoinResults) if (b) cnt++;
            return cnt;
        }
    }

    // enum 사용: bool이면 동점을 표현 못함
    public ClashResult result;

    public int damageDealt;

    public bool playerWinsClash => result == ClashResult.PlayerWin;
    public bool enemyWinsClash  => result == ClashResult.EnemyWin;

    public ClashData(CardData pCard, CardData eCard)
    {
        playerCard = pCard;
        enemyCard  = eCard;
        playerCoinResults = new List<bool>();
        enemyCoinResults  = new List<bool>();
    }

    public override string ToString()
    {
        return $"[ClashData] 플레이어 {playerCard?.cardName}({playerFinalPower}) vs " +
               $"적 {enemyCard?.cardName}({enemyFinalPower}) → {result}, 피해 {damageDealt}";
    }
}

/// <summary>
/// 클래시 승패 결과.
/// </summary>
public enum ClashResult
{
    PlayerWin,  // 플레이어 위력 > 적 위력
    EnemyWin,   // 적 위력 > 플레이어 위력
    Draw        // 동점 → 양쪽 모두 피해 없음
}
