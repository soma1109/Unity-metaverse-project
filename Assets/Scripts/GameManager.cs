using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using UnityEngine.Playables;
using System.Reflection.Metadata.Ecma335;
using UnityEngine.PlayerLoop;
using System;

public class GameManager : MonoBehaviour
{
    [Header("scriptの参照")]
    [SerializeField] private DeckManager deckManager;
    [SerializeField] private YakuManager yakuManager;
    [SerializeField] private UIManager uiManager;
    [SerializeField] private HandUIManager handUIManager;
    [SerializeField] private FieldUIManager fieldUIManager;
    [SerializeField] private DisplayUIManager displayUIManager;
    [SerializeField] private GetUIManager getUIManager;
    [SerializeField] private PopupManager popupManager;

    [Header("Debug / 検証用")]
    [SerializeField] private bool forceThreeOfAKindOnStart = false; // 検証用：指定月を3枚場に出す
    [SerializeField] private bool forceFourOfAKindOnStart = false;  // 検証用：指定月を4枚場に出す
    [SerializeField] private int debugTargetMonth = 1;               // 検証用に揃える月（1〜12）

    // --- 選択状態を管理する変数 ---
    private GameObject selectedHandCard = null;        // 現在選択（持ち上げ）されている手札のカード
    private GameObject selectedDisplayCard = null;     // 現在選択（持ち上げ）されている見せ札のカード
    private bool isWaitingForFieldSelection = false;   // 同じ月が複数あって場札を選ぶのを待っている状態か    
    private List<int> validTargetFieldSlots = new List<int>();

    // 親が決まったかどうか、どちらが親になったかを保持する変数など
    public bool isDecidingDealer = false;

    // ゲームの進行状況に関するフラグ
    private bool isGameStarting  = false; //ゲームが進行中か
    private int roundCount = 0; //ラウンド数
    private bool isMyTurn = false; //自分のターンか相手のターンか
    private PlayerType currentDealer; //親がどちらのプレイヤーかを保持する
    private bool isProcessing = false; //何らかの処理中か
    private bool canDecideHandCard = false; //自分のターンで出す手札を選んだかどうか
    private bool hasYakuInTheTurn = false; //そのターンに役が成立したか
    private int halfTurnCount = 0; //ターンのカウント (相手と自分のターンの合計)　2ずターン数を増やすため

    // 点数を保持するリストなど
    private List<int> myScoresPerTurn = new List<int>(); //自分のターンごとの点数のリスト
    private List<int> enemyScoresPerTurn = new List<int>(); //相手のターンごとの点数のリスト
    private List<int> myScoresPerRound = new List<int>(); //自分のラウンドごとの点数のリスト
    private List<int> enemyScoresPerRound = new List<int>(); //相手のラウンドごとの点数のリスト

    // HP管理
    [SerializeField] private HealthGauge myHealthGauge;
    [SerializeField] private HealthGauge enemyHealthGauge;
    private float myHealthRate = 1f;
    private float enemyHealthRate = 1f;
    float healthValue; // healthValueは一時的においてる値だからhealthGaugeの値を参照するようにしてる
    private void Awake()
    {
        healthValue = myHealthGauge.healthValue; // 一旦敵味方どちらも100fとするが、将来的には要変更;
    }

    // レート管理
    float defaultRate = 1f;
    private float myRate = 1f;
    private float enemyRate = 1f;
    private float multByKoikoi = 2f;

    // こいこい回数管理
    private int myKoikoiCount = 0;
    private int enemyKoikoiCount = 0;


    // 外部（CardControllerなど）から「今手札をクリックしていいか？」を確認するための窓口
    public bool CanPlayerClickHand()
    {
        // 自分のターンじゃなくて処理中なら、クリック不可！
        if (!isMyTurn || isProcessing) return false;
        // 手札を出す権利がすでに無くなっていても不可！
        if (!canDecideHandCard) return false;

        return true;
    }

    public void GameStart()
    {
        ResetMatchState();
        StartCoroutine(GameStartRoutine());
    }

    public void StartNextRound()
    {
        roundCount++;
        ResetRoundStates();
        UpdateRate();
        UpdateResultUI();
        StartCoroutine(GameStartRoutine());
    }
    private IEnumerator GameStartRoutine()
    {
        isGameStarting = true;
        isProcessing = true;
        Debug.Log("=== ゲームスタート処理開始 ===");

        uiManager.UpdateTurnText(isMyTurn, -1);

        if (roundCount == 0)
        {
        yield return StartCoroutine(DecideInitialDealer());
        }

        yield return StartCoroutine(deckManager.OnGameStartButtonClicked());

        handUIManager.RefreshHandUI(deckManager.GetMyHandCards());
        fieldUIManager.RefreshFieldUI(deckManager.GetFieldSlotCardLists());

        yield return new WaitForSeconds(1.0f);

        isProcessing = false; //処理中のフラグを解除

        UpdateResultUI();

        // ラウンドカウントを1にする
        roundCount = 1;
        //親がどちらかによって最初のターンを決める
        if (currentDealer == PlayerType.Player1)
        {
            Debug.Log(" プレイヤーが親です");
            isMyTurn = true;
            canDecideHandCard = true;
        }
        else
        {
            Debug.Log(" 相手プレイヤー(CPU)が親です");
            isMyTurn = false;
            ExecuteCPUTurn();
        }

        halfTurnCount = 0;
        halfTurnCount++;

        uiManager.UpdateTurnText(isMyTurn, 1);


    }

    private void ResetMatchState()
    {
        isProcessing = true;
        roundCount = 0;
        Debug.Log("=== マッチ開始時の全情報リセット処理開始 ===");

        deckManager.CardsOn3DCleanUp(); //山札・手札・場札・見せ札をすべてリセット
        ResetUI();
        ResetFlagsAndListsAndStates();

        isProcessing = false;
    }

    private void ResetRoundStates()
    {
        isProcessing = true;
        Debug.Log("=== ラウンド開始時に必要な情報以外リセット");

        deckManager.CardsOn3DCleanUp(); //山札・手札・場札・見せ札をすべてリセット
        ResetUI();
        ResetFlagsAndListsAndStates();

        isProcessing = false;
    }

    private void ResetFlagsAndListsAndStates()
    {
        selectedHandCard = null;
        selectedDisplayCard = null;
        isWaitingForFieldSelection = false;    
        validTargetFieldSlots = new List<int>();
        canDecideHandCard = false;
        myScoresPerTurn = new List<int>();
        enemyScoresPerTurn = new List<int>();
        myKoikoiCount = 0;
        enemyKoikoiCount = 0;

        if (roundCount == 0)
        {
            myScoresPerRound = new List<int>();
            enemyScoresPerRound = new List<int>();

            myHealthRate = 1f;
            enemyHealthRate = 1f;
        }
    }

    private void ResetUI()
    {
        handUIManager.RefreshHandUI(deckManager.GetMyHandCards());
        fieldUIManager.RefreshFieldUI(deckManager.GetFieldSlotCardLists());
        getUIManager.RefreshGetCardUI(deckManager.GetPlayerCollection().GetAllLists(), PlayerType.Player1);
        getUIManager.RefreshGetCardUI(deckManager.GetEnemyCollection().GetAllLists(), PlayerType.Player2);
        displayUIManager.RefreshDisplayUI(deckManager.GetDisplayCards());
        
        if (roundCount == 0)
        {
        myHealthGauge.SetHealthValue(1f);
        enemyHealthGauge.SetHealthValue(1f);
        }
    }

    // ★ボタンから直接押されたときに呼ばれる「窓口用の普通のメソッド」
    public void OnClickDecideDealerButton()
    {
        // ★もしすでに処理中だったら、連打されても無視する！
        if (isDecidingDealer)
        {
            Debug.Log("現在、親決め処理中です。終わるまでお待ちください！");
            return;
        }
        
        deckManager.PileUpCards();
        // ここでコルーチンを起動する！
        StartCoroutine(DecideInitialDealer());
    }

    /// <summary>
    /// 最初の親を決めるコルーチン（決まるまで引き直すループ処理）
    /// </summary>
    public IEnumerator DecideInitialDealer()
    {
        isDecidingDealer = true;

        deckManager.PileUpCards();

        bool isDecided = false;
        // 何回特別枠に引いたかを記憶
        int SpecialCardsCount = 0;

        while (!isDecided)
        {
            Debug.Log("親決め処理開始");

            // 1. プレイヤーと敵がそれぞれ山札から1枚引く（CardDataを持っていると仮定）
            yield return StartCoroutine(deckManager.PlaceCardFromDeckToSpecialSlot(PlayerType.Player1));
            List<GameObject> playerSpecialCards = deckManager.GetMySpecialCards();
            GameObject playerSpecialCard = playerSpecialCards[SpecialCardsCount];
            yield return StartCoroutine(deckManager.PlaceCardFromDeckToSpecialSlot(PlayerType.Player2));
            List<GameObject> enemySpecialCards = deckManager.GetEnemySpecialCards();
            GameObject enemySpecialCard = enemySpecialCards[SpecialCardsCount];

            if (playerSpecialCard == null || enemySpecialCard == null)
            {
                Debug.LogError("山札にカードが足りません！");
                yield break;
            }

            CardData playerData = playerSpecialCard.GetComponent<CardData>();
            CardData enemyData = enemySpecialCard.GetComponent<CardData>();

            //Debug.Log($"プレイヤーが引いた札: {playerData.month}月 / 敵が引いた札: {enemyData.month}月");

            // 2. 月の大小を比較する（※花札の基本は「月が小さい方」が親）
            if (playerData.month < enemyData.month)
            {
                currentDealer = PlayerType.Player1;
                isDecided = true;
                //Debug.Log($"【親決定】プレイヤーの月（{playerData.month}月）の方が小さいため、プレイヤーが親です！");
            }
            else if (enemyData.month < playerData.month)
            {
                currentDealer = PlayerType.Player2;
                isDecided = true;
                //Debug.Log($"【親決定】敵の月（{enemyData.month}月）の方が小さいため、敵が親です！");
            }
            else
            {
                //Debug.Log($"お互い {playerData.month}月 で同点です！もう一度引き直します！");
                // 同点の場合はループが継続してもう一度引き直す
            }

            // 演出として少しウェイト（待機）を入れるとプレイヤーに見やすくて親切
            yield return new WaitForSeconds(3f);

            SpecialCardsCount += 1;

            // TODO: 引いたカードを山札に戻す、または場札にするなどの片付け処理をここに挟む
        }

        // 3. 親が決まったら、引いたカードを山札に一旦すべて戻してシャッフルする処理へ繋げる
        deckManager.PileUpCards();

        isDecidingDealer = false;
        Debug.Log("親決めと山札のリセットが完了");
    }

    // プレイヤーが手札のカードをクリックしたときの処理
    public void OnHandCardClicked(GameObject clickedCard)
    {
        if (!isMyTurn || isProcessing)
        {
            Debug.Log("今は自分のターンではない");
            return;
        }
        if (!canDecideHandCard)
        {
            Debug.Log("手札から場札への処理は終了している");
            return;
        }

        // --- パターン1：すでに別のカードが選択されていて、それとは「違うカード」をクリックした場合 ---
        if (selectedHandCard != null && selectedHandCard != clickedCard)
        {
            ResetCardPosition(selectedHandCard);

            selectedHandCard = clickedCard;
            LiftCardUp(selectedHandCard);
            handUIManager.SetLiftedCardBy3D(selectedHandCard);
            //Debug.Log(clickedCard.name + " を選択した（1回目のクリック）");

            // 新しく選んだカードについて、同じ月の場札が複数あるか事前にチェックする
            CheckCardMatching(selectedHandCard, CardSource.FromHand);
            return;
        }

        // --- パターン2：「初めて」手札のカードをクリックした場合 ---
        if (selectedHandCard == null)
        {
            selectedHandCard = clickedCard;
            LiftCardUp(selectedHandCard);
            handUIManager.SetLiftedCardBy3D(selectedHandCard);
            //Debug.Log(clickedCard.name + " を選択したで（1回目のクリック）");

            // 選んだカードについて、同じ月の場札が複数あるか事前にチェックする
            CheckCardMatching(selectedHandCard, CardSource.FromHand);
            return;
        }

        // --- パターン3：すでに選択されているカードを「もう一度」クリックした場合（2回目のクリック＝決定！） ---
        if (selectedHandCard == clickedCard)
        {
            // もし「同じ月が複数あるから場の選択を待っている状態」のときに同じ手札をもう一度クリックしたら、選択キャンセルにする
            if (isWaitingForFieldSelection)
            {
                //Debug.Log("選択をキャンセルしたで！");
                ResetCardPosition(selectedHandCard);
                handUIManager.ResetCardLift();
                isWaitingForFieldSelection = false;
                validTargetFieldSlots.Clear();
                selectedHandCard = null;
                return;
            }

            //Debug.Log(clickedCard.name + " が決定されたで！場に出す処理を開始するよ！");

            canDecideHandCard = false; //場に出す札が決定された瞬間に手札を出せないようにする
            
            ResetCardPosition(selectedHandCard);
            
            // 1枚だけ、または空きスロットに置く処理を実行
            ExecuteNormalPlay(selectedHandCard, CardSource.FromHand, PlayerType.Player1);

            selectedHandCard = null;

            handUIManager.RefreshHandUI(deckManager.GetMyHandCards()); //UI手札を更新
            fieldUIManager.RefreshFieldUI(deckManager.GetFieldSlotCardLists());
        }
    }

    // カードを少し上に持ち上げる処理
    private void LiftCardUp(GameObject card)
    {
        Vector3 pos = card.transform.localPosition;
        card.transform.localPosition = new Vector3(pos.x, pos.y + 0.5f, pos.z);
    }

    // カードの位置を元の高さに戻す処理
    private void ResetCardPosition(GameObject card)
    {
        Vector3 pos = card.transform.localPosition;
        card.transform.localPosition = new Vector3(pos.x, pos.y - 0.5f, pos.z);
    }

    // ★【新設】手札をクリックした時点で、同じ月の場札が複数あるかを事前チェックする関数
    private void CheckCardMatching(GameObject selectedCard, CardSource source)
    {
        CardData playedCardData = selectedCard.GetComponent<CardData>();
        if (playedCardData == null) return;

        int targetMonth = playedCardData.month;
        List<GameObject>[] fieldSlotCardLists = deckManager.GetFieldSlotCardLists();

        List<int> matchingFieldSlots = new List<int>();

        for (int i = 0; i < fieldSlotCardLists.Length; i++)
        {
            if (fieldSlotCardLists[i] == null || fieldSlotCardLists[i].Count == 0) continue;

            GameObject fieldCard = fieldSlotCardLists[i][0]; // 1枚目をチェック
            CardData fieldCardData = fieldCard.GetComponent<CardData>();
            if (fieldCardData != null && fieldCardData.month == targetMonth)
            {
                matchingFieldSlots.Add(i);
            }
        }

        // もし同じ月の場札が「2枚以上」ある場合
        if (matchingFieldSlots.Count > 1)
        {
            isWaitingForFieldSelection = true;
            if (source == CardSource.FromHand)
            {
                selectedHandCard = selectedCard;
            }
            else if (source == CardSource.FromDisplay)
            {
                selectedDisplayCard = selectedCard;
            }
            validTargetFieldSlots = matchingFieldSlots;
            //Debug.Log("同じ月の場札が複数あるで！ 持ち上がったまま、合わせたい場札のカードをどれかクリックしてな！");
        }
        else
        {
            // 1枚以下なら、選択待ちにはせず、2回目のクリックを待つ状態にする
            isWaitingForFieldSelection = false;
        }
    }

    // 場に札を出す処理（同じ月が1枚、または0枚のとき）
    private void ExecuteNormalPlay(GameObject selectedCard, CardSource source, PlayerType player)
    {
        CardData playedCardData = selectedCard.GetComponent<CardData>();
        if (playedCardData == null) return;

        int targetMonth = playedCardData.month;
        List<GameObject>[] fieldSlotCardLists = deckManager.GetFieldSlotCardLists();

        List<int> matchingFieldSlots = new List<int>();
        for (int i = 0; i < fieldSlotCardLists.Length; i++)
        {
            if (fieldSlotCardLists[i] == null || fieldSlotCardLists[i].Count == 0) continue;

            GameObject fieldCard = fieldSlotCardLists[i][0];
            CardData fieldCardData = fieldCard.GetComponent<CardData>();
            if (fieldCardData != null && fieldCardData.month == targetMonth)
            {
                matchingFieldSlots.Add(i);
            }
        }

        if (matchingFieldSlots.Count == 1)
        {
            int targetSlotIndex = matchingFieldSlots[0];

            if (source == CardSource.FromHand)
            {
                deckManager.PlaceCardFromHandToField(selectedCard, targetSlotIndex, player);
            }
            else if (source == CardSource.FromDisplay)
            {
                deckManager.PlaceCardFromDisplayToField(selectedCard, targetSlotIndex, player);
            }
            fieldUIManager.RefreshFieldUI(deckManager.GetFieldSlotCardLists());
            //Debug.Log("同じ月の場札が1枚だったので自動で合わせました！");
        }
        else
        {
            int emptySlotIndex = GetLowestEmptyFieldSlot(fieldSlotCardLists);
            if (emptySlotIndex != -1)
            {
                if (source == CardSource.FromHand)
                {
                    deckManager.PlaceCardFromHandToField(selectedCard, emptySlotIndex, player);
                }
                else if (source == CardSource.FromDisplay)
                {
                    deckManager.PlaceCardFromDisplayToField(selectedCard, emptySlotIndex, player);
                }
                fieldUIManager.RefreshFieldUI(deckManager.GetFieldSlotCardLists());
                //Debug.Log("同じ月の場札がないため、一番若い空きスロットに置きました！");
            }
            else
            {
                Debug.Log("場札に空きスペースがありません！");
            }
        }
    }

    // 見せ札がクリックされたときの処理
    public void OnDisplayCardClicked(GameObject clickedDisplayCard)
    {
        // --- パターン1：すでに別のカードが選択されていて、それとは「違うカード」をクリックした場合 ---
        if (selectedDisplayCard != null && selectedDisplayCard != clickedDisplayCard)
        {
            ResetCardPosition(selectedDisplayCard);

            selectedDisplayCard = clickedDisplayCard;
            LiftCardUp(selectedDisplayCard);
            displayUIManager.SetLiftedCardBy3D(selectedDisplayCard);
            //Debug.Log(clickedDisplayCard.name + " を選択した（1回目のクリック）");

            // 新しく選んだカードについて、同じ月の場札が複数あるか事前にチェックする
            CheckCardMatching(selectedDisplayCard, CardSource.FromDisplay);
            return;
        }

        // --- パターン2：「初めて」見せ札のカードをクリックした場合 ---
        if (selectedDisplayCard == null)
        {
            selectedDisplayCard = clickedDisplayCard;
            LiftCardUp(selectedDisplayCard);
            displayUIManager.SetLiftedCardBy3D(selectedDisplayCard);
            //Debug.Log(clickedDisplayCard.name + " を選択した（1回目のクリック）");

            // 選んだカードについて、同じ月の場札が複数あるか事前にチェックする
            CheckCardMatching(selectedDisplayCard, CardSource.FromDisplay);
            return;
        }

        // --- パターン3：すでに選択されているカードを「もう一度」クリックした場合（2回目のクリック＝決定！） ---
        if (selectedDisplayCard == clickedDisplayCard)
        {
            // もし「同じ月が複数あるから場の選択を待っている状態」のときに同じ手札をもう一度クリックしたら、選択キャンセルにする
            if (isWaitingForFieldSelection)
            {
                //Debug.Log("選択をキャンセルした");
                ResetCardPosition(selectedDisplayCard);
                displayUIManager.ResetCardLift();
                isWaitingForFieldSelection = false;
                validTargetFieldSlots.Clear();
                selectedDisplayCard = null;
                return;
            }

            //Debug.Log(clickedDisplayCard.name + " が決定された！場に出す処理を開始するよ！");
            
            ResetCardPosition(selectedDisplayCard);
            
            // 1枚だけ、または空きスロットに置く処理を実行
            ExecuteNormalPlay(selectedDisplayCard, CardSource.FromDisplay, PlayerType.Player1);

            selectedDisplayCard = null;
        }
    }

    // 場札がクリックされたときの処理
    public void OnFieldCardClicked(GameObject clickedFieldCard)
    {
        if (!isWaitingForFieldSelection) return;

        List<GameObject>[] fieldSlotCardLists = deckManager.GetFieldSlotCardLists();
        int clickedSlotIndex = -1;

        for (int i = 0; i < fieldSlotCardLists.Length; i++)
        {
            if (fieldSlotCardLists[i] != null && fieldSlotCardLists[i].Contains(clickedFieldCard))
            {
                clickedSlotIndex = i;
                break;
            }
        }

        if (validTargetFieldSlots.Contains(clickedSlotIndex))
        {
            canDecideHandCard = false; //場札に出す札を選択されたらフラグ解除 (※ただしこれは見せ札を出すときも呼ばれてることに注意)
            // 持ち上がっている札の位置を元に戻してから場に置く
            if (selectedHandCard != null)
            {
                ResetCardPosition(selectedHandCard);
                deckManager.PlaceCardFromHandToField(selectedHandCard, clickedSlotIndex, PlayerType.Player1);
            }

            if (selectedDisplayCard != null)
            {
                ResetCardPosition(selectedDisplayCard);
                deckManager.PlaceCardFromDisplayToField(selectedDisplayCard, clickedSlotIndex, PlayerType.Player1);
            }

            handUIManager.RefreshHandUI(deckManager.GetMyHandCards());
            fieldUIManager.RefreshFieldUI(deckManager.GetFieldSlotCardLists());
            
            // 状態をすべてリセット
            isWaitingForFieldSelection = false;
            validTargetFieldSlots.Clear();
            selectedHandCard = null;
            selectedDisplayCard = null;
            

            //Debug.Log("選んだ場札とのペアリングが完了したで！");
        }
        else
        {
            Debug.Log("そこは合わせられないカードやで！");
        }
    }

    private int GetLowestEmptyFieldSlot(List<GameObject>[] fieldSlotCardLists)
    {
        for (int i = 0; i < fieldSlotCardLists.Length; i++)
        {
            if (fieldSlotCardLists[i] == null || fieldSlotCardLists[i].Count == 0) return i;
        }
        return -1;
    }

    public void OnHandCardMovedToField()
    {
        fieldUIManager.RefreshFieldUI(deckManager.GetFieldSlotCardLists());
    }

    public void OnActionFromHandFinished(PlayerType player)
    {
        Debug.Log("プレイヤーの手札処理が完了");

        //場札UIを更新
        fieldUIManager.RefreshFieldUI(deckManager.GetFieldSlotCardLists());

        //持ち札UIを更新
        List<GameObject>[] heldCards;
        if (player == PlayerType.Player1)
        {
            PlayerCollection playerCollection = deckManager.GetPlayerCollection();
            heldCards = playerCollection.GetAllLists();
        }
        else
        {
            PlayerCollection enemyCollection = deckManager.GetEnemyCollection();
            heldCards = enemyCollection.GetAllLists();
        }
        getUIManager.RefreshGetCardUI(heldCards, player);

        //山札から見せ札を出す関数を呼ぶ
        deckManager.PlaceCardFromDeckToDisplay();

        if (player == PlayerType.Player2)
        {
            List<GameObject> displayCards = deckManager.GetDisplayCards();
            if (displayCards != null && displayCards.Count > 0)
            {
                GameObject displayCard = displayCards[0];

                // 3. 共通の判定器で「どこに置くべきか」を計算
                CardMatchResult matchResult = EvaluateCardMatching(displayCard);
                
                int targetSlotIndex = -1;
                if (matchResult.matchingSlots.Count > 0)
                {
                    // CPUの場合、同じ月が複数（2枚）あったらとりあえず最初の1枚に合わせる（あるいはランダム等）
                    targetSlotIndex = matchResult.matchingSlots[0];
                }
                else
                {
                    targetSlotIndex = matchResult.emptySlotIndex;
                }

                if (targetSlotIndex != -1)
                {
                    deckManager.PlaceCardFromDisplayToField(displayCard, targetSlotIndex, player);
                }
            }
            else
            {
                Debug.Log("見せ札なし");
            }
        }
    }

    public void OnDisplayCardMovedFromDeck()
    {
        displayUIManager.RefreshDisplayUI(deckManager.GetDisplayCards());
    }

    public void OnDisplayCardMovedToField()
    {
        displayUIManager.RefreshDisplayUI(deckManager.GetDisplayCards());
        fieldUIManager.RefreshFieldUI(deckManager.GetFieldSlotCardLists());
    }

    public void OnDisplayPlayFinished(PlayerType player)
    {
        Debug.Log("見せ札からのプレイ完了");

        //場札UIを更新
        fieldUIManager.RefreshFieldUI(deckManager.GetFieldSlotCardLists());

        //持ち札UIを更新
        List<GameObject>[] heldCards;
        if (player == PlayerType.Player1)
        {
            PlayerCollection playerCollection = deckManager.GetPlayerCollection();
            heldCards = playerCollection.GetAllLists();
        }
        else
        {
            PlayerCollection enemyCollection = deckManager.GetEnemyCollection();
            heldCards = enemyCollection.GetAllLists();
        }
        getUIManager.RefreshGetCardUI(heldCards, player);

        turnSwitching(player);
    }

    // 【共通の判定関数】指定したカードを置くべき場所をチェックする
    // 戻り値：判定結果のデータ（何枚マッチしたか、スロットのリスト等）
    private CardMatchResult EvaluateCardMatching(GameObject card)
    {
        CardData cardData = card.GetComponent<CardData>();
        if (cardData == null) return null;

        int targetMonth = cardData.month;
        List<GameObject>[] fieldSlotCardLists = deckManager.GetFieldSlotCardLists();
        List<int> matchingFieldSlots = new List<int>();

        // 1. 場札から同じ月のカードを探す
        for (int i = 0; i < fieldSlotCardLists.Length; i++)
        {
            if (fieldSlotCardLists[i] == null || fieldSlotCardLists[i].Count == 0) continue;

            GameObject fieldCard = fieldSlotCardLists[i][0];
            CardData fieldCardData = fieldCard.GetComponent<CardData>();
            if (fieldCardData != null && fieldCardData.month == targetMonth)
            {
                matchingFieldSlots.Add(i);
            }
        }

        CardMatchResult result = new CardMatchResult();
        result.matchingSlots = matchingFieldSlots;
        result.emptySlotIndex = GetLowestEmptyFieldSlot(fieldSlotCardLists);
        return result;
    }

    // 判定結果をまとめるための小さなクラス（構造体みたいなもの）
    private class CardMatchResult
    {
        public List<int> matchingSlots = new List<int>(); // 同じ月があったスロットのリスト
        public int emptySlotIndex = -1;                   // 空きスロットの番号
    }

    public void ExecuteCPUTurn()
    {
        Debug.Log("--- CPUのターン開始 ---");

        // 1. CPUが山札から1枚引く
        //deckManager.DrawCardForPlayer(PlayerType.Player2);
        
        List<GameObject> cpuHand = deckManager.GetEnemyHandCards(); 
        if (cpuHand.Count == 0) return;

        // 2. 手札からランダムに1枚選ぶ
        int randomCardIndex = UnityEngine.Random.Range(0, cpuHand.Count);
        GameObject chosenCard = cpuHand[randomCardIndex];
        cpuHand.RemoveAt(randomCardIndex);

        // 3. 共通の判定器で「どこに置くべきか」を瞬時に計算！
        CardMatchResult matchResult = EvaluateCardMatching(chosenCard);
        
        int targetSlotIndex = -1;
        if (matchResult.matchingSlots.Count > 0)
        {
            // CPUの場合、同じ月が複数（2枚）あったらとりあえず最初の1枚に合わせる（あるいはランダム等）
            targetSlotIndex = matchResult.matchingSlots[0];
        }
        else
        {
            targetSlotIndex = matchResult.emptySlotIndex;
        }

        // 4. 決まったスロットにCPUのカードを配置する処理を呼ぶ
        if (targetSlotIndex != -1)
        {
            deckManager.PlaceCardFromHandToField(chosenCard, targetSlotIndex, PlayerType.Player2);
            fieldUIManager.RefreshFieldUI(deckManager.GetFieldSlotCardLists());
        }

        Debug.Log("CPUの手札処理終了");
    }


    public void turnSwitching(PlayerType player)
    {
        Debug.Log("ターン切り替え処理開始");
        halfTurnCount++;
        int turnCount = (halfTurnCount + 1) / 2;

        // レート更新
        UpdateRate();
        UpdateResultUI();

        List<GameObject> myHandCards = deckManager.GetMyHandCards();
        List<GameObject> enemyHandCards = deckManager.GetEnemyHandCards();

        if (player == PlayerType.Player1)
        {
            //自分のターンが終わった場合
            PlayerCollection playerCollection = deckManager.GetPlayerCollection();
            YakuResult myResult = yakuManager.EvaluateYaku(playerCollection);
            myScoresPerTurn.Add(myResult.totalScore);

            int count = myScoresPerTurn.Count;
            bool shouldOpenPopup = false;

            if (count >= 2)
            {
                shouldOpenPopup = myScoresPerTurn[count - 2] < myScoresPerTurn[count - 1];
            }
            else if (count == 1)
            {
                shouldOpenPopup = myResult.totalScore != 0;
            }

            if (shouldOpenPopup)
            {
                if (myHandCards.Count == 0)
                {
                    AddScoresPerRound();
                    currentDealer = PlayerType.Player1;
                    if (UpdateHP(PlayerType.Player2))
                    {
                        StartNextRound();
                    }
                    return;
                }
                isMyTurn = false;
                
                uiManager.UpdateTurnText(isMyTurn, turnCount);

                popupManager.OpenKoikoiPopup(OnKoikoiDecision);
                return;
            }

            isMyTurn = false;
            ExecuteCPUTurn();
        }
        else
        {
            //相手のターンが終わった場合
            PlayerCollection enemyCollection = deckManager.GetEnemyCollection();
            YakuResult enemyResult = yakuManager.EvaluateYaku(enemyCollection);
            enemyScoresPerTurn.Add(enemyResult.totalScore);

            int count = enemyScoresPerTurn.Count;
            bool shouldDecideKoikoiOrAgari = false;

            if (count >= 2)
            {
                shouldDecideKoikoiOrAgari = enemyScoresPerTurn[count - 2] < enemyScoresPerTurn[count - 1];
            }
            else if (count == 1)
            {
                shouldDecideKoikoiOrAgari = enemyResult.totalScore != 0;
            }

            if (shouldDecideKoikoiOrAgari)
            {
                isMyTurn = true;
                
                uiManager.UpdateTurnText(isMyTurn, turnCount);

                // ランダムであがりかこいこいする
                int random = UnityEngine.Random.Range(0, 10);
                if (enemyHandCards.Count == 0) random = 0; //手札がない場合は絶対に上がる処理にする
                if (random < 5)
                {
                    // CPUのあがり
                    AddScoresPerRound();
                    currentDealer = PlayerType.Player2;
                    if (UpdateHP(PlayerType.Player1))
                    {
                        StartNextRound();
                    }
                }
                else
                {
                    // CPUのこいこい
                    Debug.Log("CPUがこいこいを選択");
                    // こいこいカウント
                    enemyKoikoiCount += 1;
                    // 両者レート増価
                    enemyRate *= multByKoikoi;
                    myRate *= multByKoikoi;
                    UpdateResultUI();

                    canDecideHandCard = true;
                }
                return;
            }

            isMyTurn = true;
            canDecideHandCard = true;
        }

        //双方手札がなくなったら親を交代して次のラウンドに
        Debug.Log($"{myHandCards.Count}:{enemyHandCards.Count}");
        if (myHandCards.Count == 0 && enemyHandCards.Count == 0)
        {
            AddScoresPerRound();
            if (currentDealer == PlayerType.Player1) currentDealer = PlayerType.Player2;
            if (currentDealer == PlayerType.Player2) currentDealer = PlayerType.Player1;
            StartNextRound();
        }

        uiManager.UpdateTurnText(isMyTurn, turnCount);
    }

    private void AddScoresPerRound()
    {
        PlayerCollection myCollection = deckManager.GetPlayerCollection();
        YakuResult myResult = yakuManager.EvaluateYaku(myCollection);
        PlayerCollection enemyCollection = deckManager.GetEnemyCollection();
        YakuResult enemyResult = yakuManager.EvaluateYaku(enemyCollection);

        myScoresPerRound.Add(myResult.totalScore);
        enemyScoresPerRound.Add(enemyResult.totalScore);
    }

    // ラウンドの勝敗に関わらず成立させた役の総得点
    public int GetMyTotalYakuScore()
    {
        int myTotalYakuScore = 0;
        foreach (int score in myScoresPerRound)
        {
            myTotalYakuScore += score;
        }
        return myTotalYakuScore;
    }

    public int GetEnemyTotalYakuScore()
    {
        int enemyTotalYakuScore = 0;
        foreach (int score in enemyScoresPerRound)
        {
            enemyTotalYakuScore += score;
        }
        return enemyTotalYakuScore;
    }

    // HP変更処理
    private bool UpdateHP(PlayerType player)
    {
        Debug.Log("HPの更新処理");

        if (player == PlayerType.Player1)
        {
            //自分がダメージを受ける場合
            PlayerCollection enemyCollection = deckManager.GetEnemyCollection();
            YakuResult enemyResult = yakuManager.EvaluateYaku(enemyCollection);
            
            float damageRate = enemyResult.totalScore / healthValue * enemyRate;
            myHealthRate -= damageRate;
            myHealthGauge.TakeDamage(damageRate);

            Debug.Log($"自分のHP:{myHealthRate * healthValue} / 相手のHP:{enemyHealthRate * healthValue}");

            if (myHealthRate <= 0)
            {
                GameFinished(PlayerType.Player2);
                return false;
            }
        }
        else if(player == PlayerType.Player2)
        {
            //相手がダメージを受ける場合
            PlayerCollection myCollection = deckManager.GetPlayerCollection();
            YakuResult myResult = yakuManager.EvaluateYaku(myCollection);

            float damageRate = myResult.totalScore / healthValue * myRate;
            enemyHealthRate -= damageRate;
            enemyHealthGauge.TakeDamage(damageRate);

            Debug.Log($"自分のHP:{myHealthRate * healthValue} / 相手のHP:{enemyHealthRate * healthValue}");

            if (enemyHealthRate <= 0)
            {
                GameFinished(PlayerType.Player1);
                return false;
            }
        }
        return true;
    }

    private void UpdateRate()
    {
        float myMult;
        PlayerCollection myCollection = deckManager.GetPlayerCollection();
        YakuResult myResult = yakuManager.EvaluateYaku(myCollection);
        int myTotalScore = GetMyTotalYakuScore() + myResult.totalScore;
        if (myTotalScore <= 10)
        {
            myMult = 1f;
        }
        else
        {
            myMult = myTotalScore / 10f;
        }

        myRate = defaultRate * myMult * (float)Mathf.Pow(2, myKoikoiCount);

        Debug.Log($"レート結果:{myRate} / default:{defaultRate} / mult:{myMult} / count:{myKoikoiCount}");


        float enemyMult;
        PlayerCollection enemyCollection = deckManager.GetEnemyCollection();
        YakuResult enemyResult = yakuManager.EvaluateYaku(enemyCollection);
        int enemyTotalScore = GetEnemyTotalYakuScore() + enemyResult.totalScore;
        if (enemyTotalScore <= 10)
        {
            enemyMult = 1f;
        }
        else
        {
            enemyMult = enemyTotalScore / 10f;
        }

        enemyRate = defaultRate * enemyMult * (float)Mathf.Pow(2, enemyKoikoiCount);

        Debug.Log($"結果:{enemyRate} / default:{defaultRate} / mult:{enemyMult} / count:{enemyKoikoiCount}");
    }

    private void OnKoikoiDecision(bool choseOnKoikoiPopup)
    {
        if (choseOnKoikoiPopup)
        {
            // 「こいこい」を選んだ場合
            popupManager.CloseKoikoiPopup();

            // こいこいカウント
            myKoikoiCount += 1;
            // こいこいによる両者のレート増加
            myRate *= multByKoikoi;
            enemyRate *= multByKoikoi;
            UpdateResultUI();

            ExecuteCPUTurn();
        }
        else
        {
            // 「あがり／勝負」を選んだ場合
            Debug.Log("あがり！ラウンド終了処理へ");
            AddScoresPerRound();
            popupManager.CloseKoikoiPopup();
            currentDealer = PlayerType.Player1;
            if (UpdateHP(PlayerType.Player2))
            {
                StartNextRound();
            }
        }
    }

    public void CalculatePoint()
    {
        if (yakuManager == null)
        {
            Debug.LogError("YakuManagerがアサインされていない");
            return;
        }

        PlayerCollection playerCollection = deckManager.GetPlayerCollection();
        PlayerCollection enemyCollection = deckManager.GetEnemyCollection();

        YakuResult myresult = yakuManager.EvaluateYaku(playerCollection);
        YakuResult enemyresult = yakuManager.EvaluateYaku(enemyCollection);

        // string.Join(", ", myresult.yakuNames) で、リストの名前を「, (カンマ)」で繋いだ1つの文章にしてくれる！
        Debug.Log($"自分の点数: {myresult.totalScore}点 [{string.Join(", ", myresult.yakuNames)}]");
        Debug.Log($"相手の点数: {enemyresult.totalScore}点 [{string.Join(", ", enemyresult.yakuNames)}]");
    }

    public void OnCardCollectionUpdated()
    {
        UpdateRate();
        UpdateResultUI();
    }

    private void UpdateResultUI()
    {
        if (yakuManager == null) return;

        PlayerCollection playerCollection = deckManager.GetPlayerCollection();
        PlayerCollection enemyCollection = deckManager.GetEnemyCollection();

        YakuResult myresult = yakuManager.EvaluateYaku(playerCollection);
        YakuResult enemyresult = yakuManager.EvaluateYaku(enemyCollection);

        int myTotalYakuScore = GetMyTotalYakuScore();
        int enemyTotalYakuScore = GetEnemyTotalYakuScore();

        // UIManagerに点数と役のリストをまとめて渡す
        if (uiManager != null)
        {
            uiManager.UpdateScoreText(
                myresult.totalScore, 
                enemyresult.totalScore, 
                myTotalYakuScore,
                enemyTotalYakuScore,
                myRate,
                enemyRate,
                myresult.yakuNames, 
                enemyresult.yakuNames
            );
        }

    }

    public IEnumerator EvaluateInitialFieldCards()
    {
        while (true)
        {
            List<GameObject>[] fieldSlotCardLists = deckManager.GetFieldSlotCardLists();

            // スロット番号(slotIdx)と、そのスロットの1枚目カードをセットで集める
            var slotEntries = new List<(GameObject card, int slotIndex)>();
            if (fieldSlotCardLists != null)
            {
                for (int slotIdx = 0; slotIdx < fieldSlotCardLists.Length; slotIdx++)
                {
                    var slotList = fieldSlotCardLists[slotIdx];
                    if (slotList != null && slotList.Count > 0 && slotList[0] != null)
                    {
                        slotEntries.Add((slotList[0], slotIdx));
                    }
                }
            }

            // 月ごとにカードと実際のスロット番号をまとめる
            var monthGroups = new Dictionary<int, (List<GameObject> cards, List<int> slotIndices)>();
            foreach (var entry in slotEntries)
            {
                CardData data = entry.card.GetComponent<CardData>();
                if (data == null) continue;

                int month = data.month;

                // 初めてその月のカードが出てきたときに、リストを作っておいてあげる
                if (!monthGroups.ContainsKey(month))
                {
                    monthGroups[month] = (new List<GameObject>(), new List<int>());
                }

                monthGroups[month].cards.Add(entry.card);
                monthGroups[month].slotIndices.Add(entry.slotIndex);
            }

            List<int> fourOfAKindMonths = new List<int>();
            var threeOfAKindGroups = new Dictionary<int, (List<GameObject> cards, List<int> slotIndices)>();

            foreach (var pair in monthGroups)
            {
                int cardCount = pair.Value.cards.Count;
                if (cardCount == 4)
                {
                    fourOfAKindMonths.Add(pair.Key);
                }
                else if (cardCount == 3)
                {
                    threeOfAKindGroups.Add(pair.Key, pair.Value);
                }
            }

            // 4枚の月がある場合は配りなおし（再配布後にまたチェックする）
            if (fourOfAKindMonths.Count > 0)
            {
                Debug.Log("[GameManager] 同じ月が4枚あるため、場札・手札を配りなおします。");
                yield return StartCoroutine(deckManager.OnGameStartButtonClicked());
                continue;
            }

            // 4枚がなく、3枚の月がある場合は重ねる
            if (threeOfAKindGroups.Count > 0)
            {
                Debug.Log($"[GameManager] 同じ月が3枚のグループを {threeOfAKindGroups.Count} 組重ねます。");
                foreach (var pair in threeOfAKindGroups)
                {
                    List<GameObject> sameMonthThree = pair.Value.cards;
                    List<int> slotIndices = pair.Value.slotIndices;

                    // 1枚目のカードが置かれているスロット番号を基準にする
                    int baseSlotIndex = slotIndices[0];
                    Transform targetPosition = sameMonthThree[0].transform;

                    for (int i = 1; i < sameMonthThree.Count; i++)
                    {
                        deckManager.RemoveCardFromField(sameMonthThree[i]);
                        yield return StartCoroutine(
                            deckManager.AnimateAndPlaceCard(
                                sameMonthThree[i],
                                targetPosition,
                                baseSlotIndex,
                                CardSource.FromField,
                                PlayerType.Player3
                            )
                        );
                    }
                }
            }

            // 4枚チェック・3枚重ねが完了したらループを抜ける
            break;
        }

        Debug.Log("[GameManager] 初期場札の評価が完了しました。");
    }

    public void OnCardMovedFromFieldToField()
    {
        fieldUIManager.RefreshFieldUI(deckManager.GetFieldSlotCardLists());
    }

    private void GameFinished(PlayerType winner)
    {
        Debug.Log($"ゲーム終了{winner}の勝利");

        deckManager.PileUpCards();

        popupManager.OpenFinishedPopup(winner);
    }

    // ---------------------------------------------------------------------------------------------------
    // ここから下はデバッグ用の関数群
    public void ApplyDebugInitialFieldOverride(List<GameObject>[] fieldSlotCardLists)
    {
        if (!forceThreeOfAKindOnStart && !forceFourOfAKindOnStart) return;
        if (fieldSlotCardLists == null) return;

        // 4枚優先にするか、3枚にするか決定（両方ONなら4枚を優先）
        int targetCount = forceFourOfAKindOnStart ? 4 : 3;
        int modifiedCount = 0;

        for (int slotIdx = 0; slotIdx < fieldSlotCardLists.Length; slotIdx++)
        {
            var slotList = fieldSlotCardLists[slotIdx];
            if (slotList == null || slotList.Count == 0 || slotList[0] == null) continue;

            CardData data = slotList[0].GetComponent<CardData>();
            if (data == null) continue;

            data.month = debugTargetMonth;
            modifiedCount++;

            if (modifiedCount >= targetCount) break;
        }

        Debug.Log($"[Debug] 場札の {modifiedCount} 枚を {debugTargetMonth} 月に強制設定しました。");
    }

    public void UpdateHealthRate(float rate)
    {
        myHealthRate -= rate/2f;
        enemyHealthRate -= rate/2f;
        Debug.Log($"[Debug] HPを減少させました。自分のHP: {myHealthRate * healthValue}, 相手のHP: {enemyHealthRate * healthValue}");
    }
}


