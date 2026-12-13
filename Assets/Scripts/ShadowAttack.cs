using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image), typeof(AudioSource))]
public class ShadowAttack : MonoBehaviour
{
    public BoardManager board;
    public Image enemyHealthFill;
    public AudioClip impactSound;
    public AudioClip playerSwordSound;

    public int maxEnemyHealth = 20;
    public float minWait = 4f;
    public float maxWait = 7f;
    public float chargeTime = 2f;
    public float hoverHeight = 60f;
    public float hoverWidth = 40f;

    private Image shadow;
    private AudioSource audioSource;
    private RectTransform rect;

    private Vector2 impactPosition;
    private Vector2 chargeStartPosition;
    private Vector3 fullScale;

    private int enemyHealth;
    private float waitLeft;
    private float hoverTime;
    private float chargeElapsed;
    private float impactLeft;
    private bool charging;

    void Start()
    {
        shadow = GetComponent<Image>();
        audioSource = GetComponent<AudioSource>();
        rect = shadow.rectTransform;

        // Scene 里摆的位置和大小就是砸下来的终点。
        impactPosition = rect.anchoredPosition;
        fullScale = rect.localScale;
        shadow.raycastTarget = false;
        shadow.enabled = true;

        enemyHealth = Mathf.Max(1, maxEnemyHealth);
        UpdateHealthBar();
        StartHovering();
    }

    void Update()
    {
        if (board == null || board.IsGameOver)
        {
            shadow.enabled = false;
            return;
        }

        if (impactLeft > 0f)
        {
            impactLeft -= Time.deltaTime;
            if (impactLeft <= 0f)
                StartHovering();
            return;
        }

        if (!charging)
        {
            hoverTime += Time.deltaTime;
            rect.anchoredPosition = HoverPosition();

            waitLeft -= Time.deltaTime;
            if (waitLeft <= 0f)
            {
                charging = true;
                chargeElapsed = 0f;
                chargeStartPosition = rect.anchoredPosition;
            }
            return;
        }

        chargeElapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(chargeElapsed / Mathf.Max(0.01f, chargeTime));

        rect.anchoredPosition = Vector2.Lerp(chargeStartPosition, impactPosition, progress);
        rect.localScale = fullScale * Mathf.Lerp(0.15f, 1f, progress);

        if (progress >= 1f)
        {
            charging = false;
            impactLeft = 0.2f;

            if (impactSound != null)
                audioSource.PlayOneShot(impactSound);

            board.ChangeHearts(-1);
        }
    }

    void StartHovering()
    {
        waitLeft = Random.Range(minWait, maxWait);
        rect.anchoredPosition = HoverPosition();
        rect.localScale = fullScale * 0.15f;
    }

    Vector2 HoverPosition()
    {
        float x = Mathf.Sin(hoverTime * 1.5f) * hoverWidth;
        return impactPosition + new Vector2(x, hoverHeight);
    }

    public void TakeDamage(int damage)
    {
        if (board == null || board.IsGameOver || enemyHealth <= 0)
            return;
        if (playerSwordSound != null)
            audioSource.PlayOneShot(playerSwordSound);
        enemyHealth = Mathf.Max(0, enemyHealth - damage);
        UpdateHealthBar();

        Debug.Log("Shadow HP: " + enemyHealth + "/" + maxEnemyHealth);

        if (enemyHealth == 0)
        {
            shadow.enabled = false;
            board.WinBattle();
        }
    }

    void UpdateHealthBar()
    {
        if (enemyHealthFill != null)
            enemyHealthFill.fillAmount = (float)enemyHealth / Mathf.Max(1, maxEnemyHealth);
    }
}