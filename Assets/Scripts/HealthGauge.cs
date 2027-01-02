using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class HealthGauge : MonoBehaviour
{
    [Header("スクリプト参照")]
    [SerializeField] private GameManager gamaManager;

    [Header("体力ゲージ")]
    [SerializeField] private GameObject healthGauge;
    private RectTransform gaugeRectTransform;
    private Vector2 baseAnchoredPos; // ゲージの初期位置を保持する変数

    [Header("残存体力ゲージ")]
    [SerializeField] private Image healthImage;
    
    [Header("残存体力の数値表示用テキスト")]
    [SerializeField] private TextMeshProUGUI healthValueText;


    // アニメーションの設定
    public float duration = 0.5f;
    public float strength = 20f;
    public int vibrate = 100;
    private Tweener shakeTween; // ゲージの揺れアニメーションを保持する変数

    // 0~1の範囲で体力の割合を保持する変数
    private float currentRate = 1f;

    // デバッグとか仮置きの数値とか
    public float debugDamageRate = 0.1f;
    public float healthValue = 100f; // 一旦敵味方どちらも100fとするが、将来的には要変更;

    private void Awake()
    {
        gaugeRectTransform = healthGauge.GetComponent<RectTransform>();
        baseAnchoredPos = gaugeRectTransform.anchoredPosition;
    }

    private void Start()
    {
        currentRate = 1f;
        healthImage.fillAmount = 1f;
        UpdateHealthValueText(0f, healthValue);
    }

    public void SetHealthValue(float rate)
    {
        UpdateHealthValueText(0f, rate * healthValue);
        SetGauge(rate);
    }

    // ダメージを受けたときの処理
    public void TakeDamage(float rate)
    {
        float prevRate = currentRate;
        float nextRate = Mathf.Clamp01(currentRate - rate);

        UpdateHealthValueText(prevRate * healthValue, nextRate * healthValue);
        SetGauge(nextRate);
    }

    public void SetGauge(float value)
    {
        value = Mathf.Clamp01(value);

        healthImage.DOKill();
        healthGauge.transform.DOKill();

        // DoTweenを連結して動かす
        healthImage.DOFillAmount(value, duration);
        PlayGaugeShake();

        currentRate = value;
    }

    // ゲージを揺らす
    private void PlayGaugeShake()
    {
        shakeTween?.Kill();
        gaugeRectTransform.anchoredPosition = baseAnchoredPos;

        shakeTween = gaugeRectTransform
            .DOShakeAnchorPos(duration / 2f, strength, vibrate)
            .OnComplete(() => gaugeRectTransform.anchoredPosition = baseAnchoredPos)
            .OnKill(() => gaugeRectTransform.anchoredPosition = baseAnchoredPos);
    }

    // 体力の数値表示を変更
    private void UpdateHealthValueText(float currentHealth, float targetHealth)
    {
        healthValueText.DOKill();

        // DOVirtual.Float(開始値, 終了値, かける時間, 数値が変わるたびに行う処理)
        DOVirtual.Float(currentHealth, targetHealth, duration, (value) => {
            int displayValue = Mathf.Max(Mathf.CeilToInt(value), 0); // 0未満にならないようにする
            healthValueText.text = displayValue.ToString();
        })
        .SetEase(Ease.OutQuad)
        .SetTarget(healthValueText); // どのオブジェクトに紐づけるかを設定することで、オブジェクトが破棄されたら自動でTweenも止まる
    }


    // デバッグ用
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.P))
        {
            Debug.Log("pキーが押された");

            TakeDamage(debugDamageRate);
            gamaManager.UpdateHealthRate(debugDamageRate);
        }
    }
}