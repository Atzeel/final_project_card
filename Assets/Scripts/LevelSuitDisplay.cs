using UnityEngine;
using UnityEngine.UI;

public class LevelSuitDisplay : MonoBehaviour
{
    public Sprite heartIcon;
    public Sprite starIcon;
    public Sprite diamondIcon;

    public Image[] attackSlots;
    public Image[] healSlots;
    public Image[] speedSlots;

    public void ShowLevel(int levelIndex)
    {
        ShowSuit(attackSlots, LevelRules.GetRecipe(levelIndex, 0));
        ShowSuit(healSlots, LevelRules.GetRecipe(levelIndex, 1));
        ShowSuit(speedSlots, LevelRules.GetRecipe(levelIndex, 2));
    }

    void ShowSuit(Image[] slots, string recipe)
    {
        if (slots == null)
            return;

        for (int i = 0; i < slots.Length; i++)
        {
            Image slot = slots[i];
            if (slot == null)
                continue;

            slot.raycastTarget = false;
            slot.enabled = i < recipe.Length;
            if (!slot.enabled)
                continue;

            char suit = recipe[i];
            if (suit == 'H')
                slot.sprite = heartIcon;
            else if (suit == 'S')
                slot.sprite = starIcon;
            else if (suit == 'D')
                slot.sprite = diamondIcon;
        }
    }
}