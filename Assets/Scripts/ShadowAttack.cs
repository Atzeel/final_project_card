using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class ShadowAttack : MonoBehaviour
{
    public BoardManager board;
    public float minWait = 6f;
    public float maxWait = 12f;
    public float slideDistance = 400f;
    public float slideTime = 0.6f;
    public float stayTime = 0.5f;

    IEnumerator Start()
    {
        Image shadow = GetComponent<Image>();
        RectTransform rect = shadow.rectTransform;

        // 记住在 Scene 里摆好的位置。这就是每次出场的终点。
        Vector2 end = rect.anchoredPosition;
        Vector2 start = end + Vector2.up * slideDistance;

        shadow.enabled = false;
        shadow.raycastTarget = false;

        while (board != null && !board.IsGameOver)
        {
            yield return new WaitForSeconds(Random.Range(minWait, maxWait));

            if (board.IsGameOver)
                break;

            rect.anchoredPosition = start;
            shadow.enabled = true;

            float elapsed = 0f;
            while (elapsed < slideTime && !board.IsGameOver)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / slideTime);
                rect.anchoredPosition = Vector2.Lerp(start, end, progress);
                yield return null;
            }

            if (board.IsGameOver)
                break;

            rect.anchoredPosition = end;
            board.ChangeHearts(-1); // 每次到位只扣一次

            yield return new WaitForSeconds(stayTime);
            shadow.enabled = false;
        }

        shadow.enabled = false;
    }
}