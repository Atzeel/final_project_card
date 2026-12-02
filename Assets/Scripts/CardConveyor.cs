using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class CardConveyor : MonoBehaviour
{
    public RectTransform cardPrefab;
    public RectTransform cardParent;
    public Sprite[] cardSprites;
    public BoardManager board;                // 接收卡牌的消除区
    
    public float spawnInterval = 2f;
    public float moveSpeed = 180f;

    public float spawnX = 700f;
    public float beltY = 350f;
    public float stopX = -700f;

    public int stackCapacity = 5;          // 左侧最多五张
    public float stackOffset = 30f;        // 每张向上露出的距离
    public float cardGap = 20f;            // 传送带上的卡牌间距

    public float releaseY = 160f;          // 拖到这个高度以下算取走

    public GameObject gameOverPanel;      // 游戏结束界面

    private bool gameOver = false;
    
    public bool IsGameOver => gameOver;
    private float timer;
    private float spacing;

    private List<int> cardBag = new List<int>();

    private List<ConveyorCard> movingCards =
        new List<ConveyorCard>();

    private List<ConveyorCard> stackedCards =
        new List<ConveyorCard>();

    void Start()
    {
        if (cardPrefab == null || cardParent == null ||
            cardSprites == null || cardSprites.Length == 0)
        {
            Debug.LogError("请填好 Card Prefab、Card Parent 和 Card Sprites。");
            enabled = false;
            return;
        }

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        spacing = cardPrefab.rect.width + cardGap;

        SpawnCard();
    }

    void Update()
    {
        if (gameOver)
            return;

        movingCards.RemoveAll(card => card == null);
        stackedCards.RemoveAll(card => card == null);

        UpdateStack();
        UpdateConveyor();

        timer += Time.deltaTime;

        if (timer >= spawnInterval)
        {
            if (EntranceIsClear())
            {
                SpawnCard();
                timer = 0f;
            }
            else if (ConveyorIsFull())
            {
                EndGame();
            }
        }
    }

    void UpdateStack()
    {
        for (int i = 0; i < stackedCards.Count; i++)
        {
            ConveyorCard card = stackedCards[i];

            if (card.IsDragging)
                continue;

            // X 不变，每张牌的 Y 增加，所以向上堆叠
            Vector2 target = new Vector2(
                stopX,
                beltY + i * stackOffset
            );

            Vector2 position = Vector2.MoveTowards(
                card.TrackPosition,
                target,
                moveSpeed * 3f * Time.deltaTime
            );

            card.SetPosition(position);
        }
    }

    void UpdateConveyor()
    {
        for (int i = 0; i < movingCards.Count; i++)
        {
            ConveyorCard card = movingCards[i];

            if (card.IsDragging)
                continue;

            bool hasSpace = stackedCards.Count < stackCapacity;

            float targetX;

            if (hasSpace)
            {
                targetX = stopX;
            }
            else
            {
                targetX = stopX + spacing; // 牌堆满了，在右边排队
            }

            if (i > 0)
            {
                float previousX = movingCards[i - 1].TrackPosition.x;

                targetX = Mathf.Max(
                    targetX,
                    previousX + spacing
                );
            }

            // 只向左移动
            float nextX = Mathf.MoveTowards(
                card.TrackPosition.x,
                Mathf.Min(card.TrackPosition.x, targetX),
                moveSpeed * Time.deltaTime
            );

            card.SetPosition(new Vector2(nextX, beltY));

            // 第一张牌到达左侧，加入待用牌堆
            if (i == 0 && hasSpace &&
                Mathf.Abs(nextX - targetX) < 0.1f)
            {
                movingCards.RemoveAt(i);
                stackedCards.Add(card);

                RestoreStackOrder();

                i--;
            }
        }
    }

    bool EntranceIsClear()
    {
        if (movingCards.Count == 0)
            return true;

        ConveyorCard lastCard =
            movingCards[movingCards.Count - 1];

        return lastCard.TrackPosition.x <= spawnX - spacing;
    }

    bool ConveyorIsFull()
    {
        if (stackedCards.Count < stackCapacity)
            return false;

        // 正在拖动时，先让玩家完成这次操作
        foreach (ConveyorCard card in stackedCards)
        {
            if (card.IsDragging)
                return false;
        }

        float previousX = stopX;

        foreach (ConveyorCard card in movingCards)
        {
            if (card.IsDragging)
                return false;

            float distance = card.TrackPosition.x - previousX;

            if (distance > spacing + 0.1f)
                return false;             // 队伍里还有空隙

            previousX = card.TrackPosition.x;
        }

        return !EntranceIsClear();
    }

    void EndGame()
    {
        gameOver = true;                  // 停止出牌和传送

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
            gameOverPanel.transform.SetAsLastSibling();
        }

        if (EventSystem.current != null)
            EventSystem.current.enabled = false;

        Debug.Log("Game Over");
    }

    int DrawCardType()
    {
        // 袋子空了，每种牌各放进去一次
        if (cardBag.Count == 0)
        {
            for (int i = 0; i < cardSprites.Length; i++)
            {
                cardBag.Add(i);
            }
        }

        // 随机抽一张，从袋子中移除
        int bagIndex = Random.Range(0, cardBag.Count);
        int cardType = cardBag[bagIndex];

        cardBag.RemoveAt(bagIndex);

        return cardType;
    }

    void SpawnCard()
    {
        RectTransform newCard =
            Instantiate(cardPrefab, cardParent);

        newCard.anchorMin = new Vector2(0.5f, 0.5f);
        newCard.anchorMax = new Vector2(0.5f, 0.5f);
        newCard.pivot = new Vector2(0.5f, 0.5f);
        newCard.localScale = Vector3.one;

        int randomIndex = DrawCardType();

        newCard.GetComponent<Image>().sprite =
            cardSprites[randomIndex];

        ConveyorCard card =
            newCard.GetComponent<ConveyorCard>();

        card.cardType = randomIndex;

        card.Setup(
            this,
            new Vector2(spawnX, beltY)
        );

        movingCards.Add(card);
    }

    public void RemoveCard(ConveyorCard card)
    {
        movingCards.Remove(card);
        stackedCards.Remove(card);

        RestoreStackOrder();
    }

    public void RestoreStackOrder()
    {
        foreach (ConveyorCard card in stackedCards)
        {
            if (card != null && !card.IsDragging)
                card.transform.SetAsLastSibling();
        }

        // 正在拖动的牌显示在最上面
        foreach (ConveyorCard card in stackedCards)
        {
            if (card != null && card.IsDragging)
                card.transform.SetAsLastSibling();
        }

        foreach (ConveyorCard card in movingCards)
        {
            if (card != null && card.IsDragging)
                card.transform.SetAsLastSibling();
        }
    }
}