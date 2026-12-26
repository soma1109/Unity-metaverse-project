using UnityEngine;

// プレイヤーの種類を識別するための「列挙型（Enum）」
public enum PlayerType
{
    Player1, // 自分
    Player2,  // 相手（CPUやマルチの対戦相手）
    Player3 // プレイヤー以外による操作(システムからの操作)
}

public enum CardSource
{
    FromHand, //手札から
    FromDisplay, //見せ札から
    FromDeck, //山札から
    FromField //場札から
}

