using System;
using TMPro;
using UnityEngine;

public class PopupManager : MonoBehaviour
{
    [Header ("DeckManagerの参照")]
    [SerializeField] private DeckManager deckManager;
    [Header ("YakuManagerの参照")]
    [SerializeField] private YakuManager yakuManager;

    [Header("こいこいpopup")]
    [SerializeField] private GameObject koikoiPanel;
    [SerializeField] private TextMeshProUGUI koikoiYakuText;
    [SerializeField] private TextMeshProUGUI koikoiPointText;

    private bool koikoiPopupIsOpen = false;

    private Action<bool> actionOnKoikoiPopup;

    private void Start()
    {
        // ゲーム開始時は閉じておく
        if (koikoiPanel != null)
        {
            koikoiPanel.SetActive(false);
        }
    }

    public void OnClickKoikoi()
    {
        var callback = actionOnKoikoiPopup;
        actionOnKoikoiPopup = null; // 先にクリアして連打二重実行を防ぐ
        callback?.Invoke(true);
    }

    public void OnClickAgari()
    {
        var callback = actionOnKoikoiPopup;
        actionOnKoikoiPopup = null;
        callback?.Invoke(false);
    }

    // 
    public void OpenKoikoiPopup(Action<bool> onDecision)
    {
        actionOnKoikoiPopup = onDecision;

        PlayerCollection playerCollection = deckManager.GetPlayerCollection();
        YakuResult myresult = yakuManager.EvaluateYaku(playerCollection);

        string myYakuStr = string.Join(", ", myresult.yakuNames);
        int myPointStr = myresult.totalScore;

        koikoiYakuText.text =  myYakuStr;
        koikoiPointText.text = $"{myPointStr}";

        koikoiPopupIsOpen = true;

        if (koikoiPanel != null)
        {
            koikoiPanel.SetActive(true);
        }

    }

    // メニュー項目が選ばれたら閉じる用
    public void CloseKoikoiPopup()
    {
        koikoiPopupIsOpen = false;
        if (koikoiPanel != null)
        {
            koikoiPanel.SetActive(false);
        }
    }
}