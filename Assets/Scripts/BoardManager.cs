using System.Collections.Generic;
using UnityEngine;

using TMPro;

[RequireComponent(typeof(AudioSource))]
public class BoardManager : MonoBehaviour
{
    [Header("card visuals")]
    public Sprite heartSprite;
    public Sprite starSprite;
    public Sprite diamondSprite;

    public Sprite highlightFrame;

    [Header("layout")]
    public int columns = 4;

    public float columnSpacing = 1.8f;
    public float columnTopY = 1.5f;
    public float cardSpacing = 0.5f;
    public int maxPerColumn = 8;
    public bool growDown = true;
    public float dropZoneHeight = 2.5f;
    
    [Header("header")]
    public int trayCount = 3;
    public float trayY = 4f;
    public float traySpacing = 2f;

    [Header("rules")]
    public bool eliminateOnFirstClick = false;
    public float popStagger = 0.06f;

    [Header("audios")]
    public AudioClip eliminateClip;
    [Range(0f, 1f)] public float eliminateVolume = 1f;

    public AudioSource eliminateSource;
    public AudioSource selectSource;
    public AudioSource bgmSource;
    public bool stopBgmOnGameOver = true;

    [Header("under-deathline")]
    public float loseLineY = -3.5f;
    public bool showLoseLine = true;

    [Header("GameOver UI")]
    public GameObject gameOverPanel;
    public TMP_Text gameOverText;
   
    bool gameOver;

    List<Card>[] columnCards;
    Card[] trayCards;
    List<Card> selected = new List<Card>();
    int score;
    
    public CardConveyor conveyor;

    public TMP_Text demoInfoText;
    public int health = 100;
    public int attack = 1;
    public int healReward = 20;
    public int healthLossPerSecond = 1;

    private float healthTimer;

    AudioSource audioSource;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;

        columnCards = new List<Card>[columns];
        for (int i = 0; i < columns; i++) columnCards[i] = new List<Card>();
        trayCards = new Card[trayCount];
    }

    //a edited
    void Start()
    {
        for (int i = 0; i < trayCount; i++) SpawnTrayCard(i);
        if (showLoseLine) CreateLoseLine();
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        PlayBgm();
    }
    
    void PlayBgm()
    {
        if (bgmSource == null || bgmSource.clip == null) return;
        bgmSource.loop = true;
        bgmSource.Stop();
        bgmSource.Play();
    }

    void Update()
    {
        if (gameOver)
            return;

        if (conveyor != null && conveyor.IsGameOver)
        {
            GameOver();
            return;
        }

        healthTimer += Time.deltaTime;

        if (healthTimer >= 1f)
        {
            healthTimer -= 1f;
            health = Mathf.Max(0, health - healthLossPerSecond);

            Debug.Log("HP: " + health + "/100");

            if (health <= 0)
                GameOver();
        }
    }
    

    static bool SpacePressed()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = UnityEngine.InputSystem.Keyboard.current;
        return kb != null && kb.spaceKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Space);
#endif
    }

    //GameOver
    void OnGUI()
    {
        if (!gameOver || gameOverPanel != null) return;
        var style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 36,
            fontStyle = FontStyle.Bold
        };
        style.normal.textColor = Color.white;
        GUI.Box(new Rect(0, 0, Screen.width, Screen.height), GUIContent.none);
        GUI.Label(new Rect(0, 0, Screen.width, Screen.height),
            "GAME OVER\nScore: " + score + "\nPress SPACE to restart", style);
    }

    void CreateLoseLine()
    {
        var go = new GameObject("LoseLine");
        go.transform.SetParent(transform, false);
        var lr = go.AddComponent<LineRenderer>();
        lr.material = new Material(Shader.Find("Sprites/Default"));
        lr.startColor = lr.endColor = Color.red;
        lr.startWidth = lr.endWidth = 0.06f;
        lr.sortingOrder = -1;
        float halfW = columns * columnSpacing * 0.5f + 0.5f;
        lr.positionCount = 2;
        lr.SetPosition(0, new Vector3(-halfW, loseLineY, 0));
        lr.SetPosition(1, new Vector3(halfW, loseLineY, 0));
    }

    //locations
    float ColumnX(int c) => (c - (columns - 1) / 2f) * columnSpacing;

    Vector3 SlotPos(int c, int index)
    {
        float dir = growDown ? -1f : 1f;
        return new Vector3(ColumnX(c), columnTopY + dir * index * cardSpacing, 0);
    }

    Vector3 TrayPos(int slot) =>
        new Vector3((slot - (trayCount - 1) / 2f) * traySpacing, trayY, 0);

    //arrange cards
    void SpawnTrayCard(int slot)
    {
        var type = (CardType)Random.Range(0, 3);
        var go = new GameObject("Card_" + type);
        go.AddComponent<SpriteRenderer>();
        go.AddComponent<BoxCollider2D>();
        var card = go.AddComponent<Card>();
        card.Init(type, SpriteOf(type), highlightFrame, this);
        card.TraySlot = slot;
        card.HomePos = TrayPos(slot);
        go.transform.position = card.HomePos;
        trayCards[slot] = card;
    }

    Sprite SpriteOf(CardType t)
    {
        switch (t)
        {
            case CardType.Heart: return heartSprite;
            case CardType.Star: return starSprite;
            default: return diamondSprite;
        }
    }
//Annie Edited Here:
    public bool TryReceiveCard(CardType type, Vector3 dropPosition)
    {
        if (gameOver)
            return false;

        // 鼠标需要在列顶部的接收区域内
        float heightDifference = Mathf.Abs(dropPosition.y - columnTopY);

        if (heightDifference > dropZoneHeight * 0.5f)
            return false;

        // 找到离鼠标最近的一列
        int bestColumn = -1;
        float bestDistance = columnSpacing * 0.5f;

        for (int c = 0; c < columns; c++)
        {
            float distance = Mathf.Abs(dropPosition.x - ColumnX(c));

            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestColumn = c;
            }
        }

        if (bestColumn < 0)
            return false;

        if (columnCards[bestColumn].Count >= maxPerColumn)
            return false;

        // 创建一张能参与她原来消除逻辑的场景卡牌
        GameObject newCard = new GameObject("Card_" + type);

        newCard.AddComponent<SpriteRenderer>();
        newCard.AddComponent<BoxCollider2D>();

        Card card = newCard.AddComponent<Card>();
        card.Init(type, SpriteOf(type), highlightFrame, this);

        card.InColumn = true;
        card.TraySlot = -1;
        card.transform.position = dropPosition;

        List<Card> list = columnCards[bestColumn];
        list.Add(card);

        card.SetOrder(list.Count);
        card.MoveTo(SlotPos(bestColumn, list.Count - 1));

        CheckGameOver(bestColumn, card);

        return true;
    }
    
    //drop cards
    public bool TryDrop(Card card)
    {
        if (gameOver) return false;
        Vector3 p = card.transform.position;

        //in card-drop deck's range
        if (Mathf.Abs(p.y - columnTopY) > dropZoneHeight * 0.5f) return false;

        //in nearest row
        int best = -1;
        float bestDist = columnSpacing * 0.5f;
        for (int c = 0; c < columns; c++)
        {
            float d = Mathf.Abs(p.x - ColumnX(c));
            if (d < bestDist) { bestDist = d; best = c; }
        }
        if (best < 0) return false;
        if (columnCards[best].Count >= maxPerColumn) return false;

        //put card in
        var list = columnCards[best];
        card.InColumn = true;
        int slot = card.TraySlot;
        card.TraySlot = -1;
        list.Add(card);
        //new cards on top
        card.SetOrder(list.Count);
        //goes down slowly
        card.MoveTo(SlotPos(best, list.Count - 1));

        //new cards filling places
        trayCards[slot] = null;
        SpawnTrayCard(slot);

        CheckGameOver(best, card);
        return true;
    }

    //select
    public void OnCardClicked(Card card)
    {
        if (gameOver) return; 
        //if 3 same cards
        if (selected.Contains(card))
        {
            EliminateSelected();
            return;
        }

        ClearSelection();

        int c = ColumnOf(card);
        if (c < 0) return;
        int idx = columnCards[c].IndexOf(card);
        int start = FindTripleStart(columnCards[c], idx);
        //if not 3 same cards=nothing
        if (start < 0) return;

        for (int i = 0; i < 3; i++)
        {
            var cd = columnCards[c][start + i];
            cd.SetSelected(true);
            selected.Add(cd);
        }

        if (eliminateOnFirstClick)
        {
            EliminateSelected();
        }
        else if (selectSource != null && selectSource.clip != null)
        {
            selectSource.PlayOneShot(selectSource.clip);
        }
    }

    int ColumnOf(Card card)
    {
        for (int c = 0; c < columns; c++)
            if (columnCards[c].Contains(card)) return c;
        return -1;
    }
    
    //a edited
    int FindTripleStart(List<Card> list, int idx)
    {
        for (int s = Mathf.Max(0, idx - 2); s <= idx; s++)
        {
            if (s + 2 >= list.Count)
                break;

            CardType first = list[s].Type;
            CardType second = list[s + 1].Type;
            CardType third = list[s + 2].Type;

            bool threeHearts =
                first == CardType.Heart &&
                second == CardType.Heart &&
                third == CardType.Heart;

            bool heartStarDiamond =
                first == CardType.Heart &&
                second == CardType.Star &&
                third == CardType.Diamond;

            if (threeHearts || heartStarDiamond)
                return s;
        }

        return -1;
    }

    void ClearSelection()
    {
        foreach (var c in selected) if (c != null) c.SetSelected(false);
        selected.Clear();
    }

    //a edited
    void EliminateSelected()
    {
        if (selected.Count != 3)
            return;

        bool threeHearts =
            selected[0].Type == CardType.Heart &&
            selected[1].Type == CardType.Heart &&
            selected[2].Type == CardType.Heart;

        bool heartStarDiamond =
            selected[0].Type == CardType.Heart &&
            selected[1].Type == CardType.Star &&
            selected[2].Type == CardType.Diamond;

        if (!threeHearts && !heartStarDiamond)
        {
            ClearSelection();
            return;
        }

        var touchedCols = new HashSet<int>();
        
        if (eliminateSource != null && eliminateSource.clip != null)
            eliminateSource.PlayOneShot(eliminateSource.clip);
        else if (eliminateClip != null)
            audioSource.PlayOneShot(eliminateClip, eliminateVolume);
        for (int i = 0; i < selected.Count; i++)
        {
            var card = selected[i];
            int c = ColumnOf(card);
            if (c >= 0) { columnCards[c].Remove(card); touchedCols.Add(c); }
            card.SetSelected(false);
            card.PlayPop(i * popStagger);
        }

        selected.Clear();
        score += 3;

        foreach (int c in touchedCols)
            Relayout(c);

        if (threeHearts)
        {
            health = Mathf.Min(100, health + healReward);
            Debug.Log("Three hearts! HP: " + health + "/100");
        }

        if (heartStarDiamond)
        {
            attack += 5;
            Debug.Log("Heart Star Diamond! ATK: " + attack);
        }
    }

    void Relayout(int c)
    {
        var list = columnCards[c];
        for (int i = 0; i < list.Count; i++)
        {
            list[i].SetOrder(i + 1);
            list[i].MoveTo(SlotPos(c, i));
        }
    }

    void CheckGameOver(int col, Card placed)
    {
        //only deciding game over with the final location of the card
        float halfH = placed.GetComponent<SpriteRenderer>().bounds.extents.y;
        float y = SlotPos(col, columnCards[col].Count - 1).y;
        bool crossed = growDown ? (y - halfH <= loseLineY) : (y + halfH >= loseLineY);
        if (crossed) { GameOver(); return; }

        //if all decks filled up
        foreach (var l in columnCards)
            if (l.Count < maxPerColumn) return;
        GameOver();
    }

    //a edited
    void GameOver()
    {
        if (gameOver)
            return;

        gameOver = true;
        ClearSelection();

        if (conveyor != null)
            conveyor.enabled = false;

        if (gameOverText != null)
            gameOverText.text = "GAME OVER";

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
            gameOverPanel.transform.SetAsLastSibling();
        }

        if (UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.enabled = false;

        if (stopBgmOnGameOver && bgmSource != null)
            bgmSource.Stop();

        Debug.Log("GAME OVER");
    }

    public void ResetGame()
    {
        CancelInvoke();
        ClearSelection();

        foreach (var list in columnCards)
        {
            foreach (var c in list) if (c != null) Destroy(c.gameObject);
            list.Clear();
        }
        for (int i = 0; i < trayCards.Length; i++)
        {
            if (trayCards[i] != null) Destroy(trayCards[i].gameObject);
            trayCards[i] = null;
        }

        score = 0;
        gameOver = false;
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        for (int i = 0; i < trayCount; i++) SpawnTrayCard(i);
        PlayBgm();
    }

    //dead line and card slots
    void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        float halfW = columns * columnSpacing * 0.5f + 0.5f;
        Gizmos.DrawLine(new Vector3(-halfW, loseLineY, 0), new Vector3(halfW, loseLineY, 0));

        Gizmos.color = Color.green;
        for (int c = 0; c < columns; c++)
        {
            float x = (c - (columns - 1) / 2f) * columnSpacing;
            Gizmos.DrawWireCube(new Vector3(x, columnTopY, 0),
                new Vector3(columnSpacing * 0.9f, dropZoneHeight, 0));
        }
    }
    
    void LateUpdate()
    {
        if (demoInfoText == null)
            return;

        demoInfoText.text =
            "current level: 1\n" +
            "level card suit: red red red + health / red blue green +ATK\n" +
            "current health: " + health + "\n" +
            "current ATK: " + attack;
    }
}