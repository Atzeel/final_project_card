using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class CardConveyor : MonoBehaviour
{
    public RectTransform cardPrefab;
    public RectTransform cardParent;
    public Sprite[] cardSprites;
    public BoardManager board; 
    
    public float spawnInterval = 2f;
    public float moveSpeed = 180f;

    public float spawnX = 700f;
    public float beltY = 350f;
    public float stopX = -700f;

    public int stackCapacity = 5; 
    public float stackOffset = 30f;
    public float cardGap = 20f;

    public float releaseY = 160f;

    public GameObject gameOverPanel;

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
                targetX = stopX + spacing;
            }

            if (i > 0)
            {
                float previousX = movingCards[i - 1].TrackPosition.x;

                targetX = Mathf.Max(
                    targetX,
                    previousX + spacing
                );
            }

            //only moving left
            float nextX = Mathf.MoveTowards(
                card.TrackPosition.x,
                Mathf.Min(card.TrackPosition.x, targetX),
                moveSpeed * Time.deltaTime
            );

            card.SetPosition(new Vector2(nextX, beltY));

            //added the header card in holding pile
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
                return false;

            previousX = card.TrackPosition.x;
        }

        return !EntranceIsClear();
    }

    void EndGame()
    {
        gameOver = true;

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
        if (cardBag.Count == 0)
        {
            for (int i = 0; i < cardSprites.Length; i++)
            {
                cardBag.Add(i);
            }
        }
        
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