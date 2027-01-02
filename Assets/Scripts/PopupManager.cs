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

    [Header("ゲーム終了popup")]
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private TextMeshProUGUI resultPopupText;
    private bool resultPopupIsOpen = false; 

    private void Start()
    {
        // ゲーム開始時は閉じておく
        if (koikoiPanel != null)
        {
            koikoiPanel.SetActive(false);
        }

        if (resultPanel != null)
        {
            resultPanel.SetActive(false);
        }
    }

    //----こいこいポップアップ------------------------------------------------------------------------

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

    //-----finishedポップアップ----------------------------------------------

    public void OpenFinishedPopup(PlayerType winner)
    {
        string resultText = winner == PlayerType.Player1 ? "YOU WIN!" : "YOU LOSE!";

        resultPopupText.text =  resultText;
        
        resultPopupIsOpen = true;

        if (resultPanel != null)
        {
            resultPanel.SetActive(true);
        }
    }

    public void OnClickFinishedPopupClose()
    {
        resultPopupIsOpen = false;
        if (resultPanel != null)
        {
            resultPanel.SetActive(false);
        }
    }
}