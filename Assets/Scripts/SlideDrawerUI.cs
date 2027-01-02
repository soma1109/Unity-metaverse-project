using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections;

public class SlideDrawerUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [Header("位置の設定（RectTransformのPos）")]
    [SerializeField] private Vector2 hiddenPosition; // 一部だけ見えている時の座標
    [SerializeField] private Vector2 shownPosition;  // 全体が見えている時の座標

    [Header("アニメーション設定")]
    [SerializeField] private float duration = 0.3f;  // 出てくる時間

    private RectTransform rectTransform;
    private Coroutine moveCoroutine;
    
    private bool isPinned = false;  // クリックで固定されているか
    private bool isHovered = false; // カーソルが乗っているか

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        // 初期位置を「一部見えている状態」にする
        rectTransform.anchoredPosition = hiddenPosition;
    }

    // カーソルが乗った時
    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        UpdateDrawerState();
    }

    // カーソルが離れた時
    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        UpdateDrawerState();
    }

    // クリックされた時
    public void OnPointerClick(PointerEventData eventData)
    {
        // 左クリックのみ反応させる
        if (eventData.button != PointerEventData.InputButton.Left) return;

        // 固定状態を反転（ON ⇔ OFF）
        isPinned = !isPinned;
        UpdateDrawerState();
    }

    // 現在の状態に合わせて出すか引っ込めるかを判定
    private void UpdateDrawerState()
    {
        // 「固定中」または「カーソルが乗っている」なら全体を表示する
        bool shouldShow = isPinned || isHovered;
        Vector2 targetPos = shouldShow ? shownPosition : hiddenPosition;

        if (moveCoroutine != null) StopCoroutine(moveCoroutine);
        moveCoroutine = StartCoroutine(SlideTo(targetPos, shouldShow));
    }

    private IEnumerator SlideTo(Vector2 targetPos, bool isOpening)
    {
        float time = 0f;
        Vector2 startPos = rectTransform.anchoredPosition;

        while (time < duration)
        {
            time += Time.deltaTime;
            float t = time / duration;

            // 開く時はと少し行き過ぎて戻る動き、閉じる時はスッと戻る動き
            float ease = isOpening ? EaseOutBack(t) : (1f - Mathf.Pow(1f - t, 3f));

            rectTransform.anchoredPosition = Vector2.LerpUnclamped(startPos, targetPos, ease);
            yield return null;
        }

        rectTransform.anchoredPosition = targetPos;
    }

    // 「にゅっ」とした弾力のあるイージング
    private float EaseOutBack(float x)
    {
        const float c1 = 1.4f; // ここを大きくすると「にゅっ」と行き過ぎる幅が増えます
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}
