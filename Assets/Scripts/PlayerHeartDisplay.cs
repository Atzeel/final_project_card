using UnityEngine;
using UnityEngine.UI;

public class PlayerHeartDisplay : MonoBehaviour
{
    public Image firstHeart;
    public Sprite fullHeart;
    public Sprite brokenHeart;
    public float spacing = 28f;

    private Image[] slots = new Image[15];
    private int highestHeartCount;

    public void ShowHearts(int currentHearts)
    {
        if (firstHeart == null)
            return;

        // 第一次显示时，用手动摆的第一颗复制出整排。
        if (slots[0] == null)
        {
            slots[0] = firstHeart;
            firstHeart.raycastTarget = false;
            Vector2 start = firstHeart.rectTransform.anchoredPosition;

            for (int i = 1; i < slots.Length; i++)
            {
                Image heart = Instantiate(firstHeart, firstHeart.transform.parent);
                heart.rectTransform.anchoredPosition =
                    new Vector2(start.x + i * spacing, start.y);
                slots[i] = heart;
            }
        }

        highestHeartCount = Mathf.Max(highestHeartCount, currentHearts);

        for (int i = 0; i < slots.Length; i++)
        {
            slots[i].enabled = i < highestHeartCount;

            if (i < currentHearts)
                slots[i].sprite = fullHeart;
            else
                slots[i].sprite = brokenHeart;
        }
    }

    public void ResetHearts(int startingHearts)
    {
        highestHeartCount = 0;
        ShowHearts(startingHearts);
    }
}