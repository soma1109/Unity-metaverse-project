using UnityEngine;
using TMPro;
using System.Collections.Generic;
using System;
using System.Runtime.Serialization;

public class UIManager : MonoBehaviour
{
    [Header("テキストUIの参照")]
    [SerializeField] private TextMeshProUGUI turnText;
    [SerializeField] private TextMeshProUGUI scoreText;

    // ターン表示を更新する窓口
    public void UpdateTurnText(bool isMyTurn, int turnCount)
    {
        if (turnText == null) return;

        if(turnCount == -1)
        {
            string defaultTurnText = "TURN";
            turnText.text = $"{defaultTurnText}";
            return;
        }

        string turnPlayer = isMyTurn ? "MY TURN" : "ENEMY'S TURN";
        turnText.text = $"TURN {turnCount} : {turnPlayer}";
    }

    // 点数表示を更新する窓口
    // 点数と役を一緒に受け取って、綺麗に画面に表示する
    public void UpdateScoreText(int myScore, int enemyScore,
                                int myTotalYakuScore, int enemyTotalYakuScore,
                                float myRate, float enemyRate,
                                List<string> myYakuNames, List<string> enemyYakuNames)
    {
        if (scoreText == null) return;

        // 役がない場合は「なし」と表示する
        string myYakuStr = (myYakuNames != null && myYakuNames.Count > 0) ? string.Join(", ", myYakuNames) : "なし";
        string enemyYakuStr = (enemyYakuNames != null && enemyYakuNames.Count > 0) ? string.Join(", ", enemyYakuNames) : "なし";

        // \n を使って改行を入れ、見やすくレイアウトする
        scoreText.text = 
            $"<< YOU >>  score: {myScore}:{myRate}:{myTotalYakuScore}[{myYakuStr}]\n" +
            $"<< CPU >>  score: {enemyScore}:{enemyRate}:{enemyTotalYakuScore}[{enemyYakuStr}]";
    }
}