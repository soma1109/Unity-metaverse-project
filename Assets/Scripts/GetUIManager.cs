using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;


public class GetUIManager : MonoBehaviour
{
    [Header("自分の獲得札を並べる親パネル")]
    [SerializeField] private Transform[] myGetPanelParent = new Transform[4]; // 4分割した各エリアの親パネルを格納する配列
    [Header("相手の獲得札を並べる親パネル")]
    [SerializeField] private Transform[] enemyGetPanelParent = new Transform[4];

    [Header("カードボタンのプレハブ")]
    [SerializeField] private GameObject getCardButtonPrefab;

    [Header("GameManagerの参照")]
    [SerializeField] private GameManager gameManager;

    [Header("並べ方設定")]
    [SerializeField] private float cardSpacing = 80f;
    [SerializeField] private float leftmostMargin = 10f;
    public enum CardCategory
    {
        Hikari, // 光
        Tane,   // タネ
        Tan,    // 短
        Kasu    // かす
    }

    // 3Dカードとそれに対応するUI用獲得札のRectangular(長方形)の領域・座標情報の辞書を再代入禁止(readonly)で用意 (addとかclearはできる)
    private readonly Dictionary<GameObject, RectTransform> getCardToUiMap = new Dictionary<GameObject, RectTransform>();

    // 獲得札のリストを受け取って、画面にボタンを並べ直す関数
    public void RefreshGetCardUI(List<GameObject>[] collectedLists, PlayerType playerType)
    {

        Transform[] panelParent = null;
        if (playerType == PlayerType.Player1)
        {
            panelParent = myGetPanelParent;
        }
        else
        {
            panelParent = enemyGetPanelParent;
        }
        // 1. いま画面に出ている古いボタンを全部キレイに消す
        for (int i = 0; i < collectedLists.Length; i++)
        {
            Transform getCardArea = panelParent[i];
            for (int c = getCardArea.childCount - 1; c >= 0; c--)
            {
                Destroy(getCardArea.GetChild(c).gameObject);
            }

        }
        getCardToUiMap.Clear();

        RectTransform prefabRect = getCardButtonPrefab.GetComponent<RectTransform>();

        for (int i = 0; i < collectedLists.Length; i++)
        {

            if (collectedLists[i] == null || collectedLists[i].Count == 0) continue;

            RectTransform areaRect = panelParent[i].GetComponent<RectTransform>();
            if (areaRect == null) continue;

            float parentLeftmost = areaRect.rect.width * -0.5f;
            float buttonHalfWidth = prefabRect.rect.width * 0.5f;
            float startX = parentLeftmost - leftmostMargin - buttonHalfWidth;

            for (int j = 0; j < collectedLists[i].Count; j++)
            {
                GameObject card3D = collectedLists[i][j];
                if (card3D == null) continue;

                // プレハブからボタン生成
                GameObject buttonObj = Instantiate(getCardButtonPrefab, panelParent[i]);
                RectTransform rect = buttonObj.GetComponent<RectTransform>();

                if (rect != null)
                {
                    float posX = startX + j * cardSpacing;
                    rect.anchoredPosition = new Vector2(posX, 0f);
                    getCardToUiMap[card3D] = rect;
                }

                // 3. 3Dカードについている CardData から Sprite を一発取得してボタンにセット！
                CardData cardData = card3D.GetComponent<CardData>();
                Image buttonImage = buttonObj.GetComponent<Image>();

                if (cardData != null && cardData.cardSprite != null && buttonImage != null)
                {
                    buttonImage.sprite = cardData.cardSprite;
                }
                else
                {
                    Debug.LogWarning($"[GetUIManager] カード {card3D.name} に CardData または cardSprite が設定されていません！");
                }
            }
        }
    }
}