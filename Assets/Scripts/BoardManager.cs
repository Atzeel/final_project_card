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
    public bool IsGameOver => gameOver;

    List<Card>[] columnCards;
    Card[] trayCards;
    List<Card> selected = new List<Card>();
    int score;
    
    public CardConveyor conveyor;
    public ShadowAttack shadowEnemy;

    public TMP_Text demoInfoText;
    public int health = 3;
    public PlayerHeartDisplay playerHeartDisplay;
    public int attack = 1;
    public int healReward = 20;
    //public int healthLossPerSecond = 1;

   // private float healthTimer;

    [Header("Levels")]
    public float[] levelSeconds = { 30f, 30f, 30f, 30f, 30f, 30f };
    public float attackSpeedMultiplier = 1f;
    public float attackSpeedReward = 0.1f;

    public LevelSuitDisplay suitDisplay;
    
    public UnityEngine.UI.Image levelTimerFill;
    private float levelDuration;

    private enum Reward { None, Attack, Heal, AttackSpeed }
    private const int LevelCount = 6;
    private int levelIndex;
    private float levelTimeLeft;
    private Reward selectedReward;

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
        SetStartingHearts();
        BeginLevel(0);
        if (demoInfoText != null)
            demoInfoText.raycastTarget = false;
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

        levelTimeLeft = Mathf.Max(0f, levelTimeLeft - Time.deltaTime);
        if (levelTimeLeft <= 0f && levelIndex + 1 < LevelCount)
            BeginLevel(levelIndex + 1);

       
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

        // 创建一张能参与原来消除逻辑的场景卡牌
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
        // Clicking a highlighted card confirms the selection.
        if (selected.Contains(card))
        {
            EliminateSelected();
            return;
        }

        ClearSelection();

        int c = ColumnOf(card);
        if (c < 0) return;
        int idx = columnCards[c].IndexOf(card);
        List<Card> cards = columnCards[c];
        int start = FindMatch(cards, idx, out int length, out selectedReward);
        if (start < 0) return;

        for (int i = 0; i < length; i++)
        {
            Card cd = cards[start + i];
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
    
    void BeginLevel(int index)
    {
        ClearSelection();
        levelIndex = index;
        levelTimeLeft = levelSeconds != null && index < levelSeconds.Length
            ? Mathf.Max(1f, levelSeconds[index])
            : 30f;
        levelDuration = levelTimeLeft;

        if (suitDisplay != null)
            suitDisplay.ShowLevel(levelIndex);
    }

    int FindMatch(List<Card> cards, int clicked, out int length, out Reward reward)
    {
        // Look for a reward first so a plain triple cannot take its place.
        for (int recipe = 0; recipe < 3; recipe++)
        {
            string pattern = LevelRules.GetRecipe(levelIndex, recipe);
            int start = FindPattern(cards, clicked, pattern);

            if (start >= 0)
            {
                length = pattern.Length;
                reward = (Reward)(recipe + 1);
                return start;
            }
        }

        reward = Reward.None;
        length = 3;
        char suit = SuitCode(cards[clicked].Type);
        return FindPattern(cards, clicked, new string(suit, 3));
    }

    int FindPattern(List<Card> cards, int clicked, string pattern)
    {
        int firstStart = Mathf.Max(0, clicked - pattern.Length + 1);
        int lastStart = Mathf.Min(clicked, cards.Count - pattern.Length);

        for (int start = firstStart; start <= lastStart; start++)
        {
            bool matches = true;
            for (int i = 0; i < pattern.Length; i++)
            {
                if (SuitCode(cards[start + i].Type) != pattern[i])
                {
                    matches = false;
                    break;
                }
            }

            if (matches) return start;
        }

        return -1;
    }

    char SuitCode(CardType type)
    {
        if (type == CardType.Heart) return 'H';
        if (type == CardType.Star) return 'S';
        return 'D';
    }

    void ClearSelection()
    {
        foreach (var c in selected) if (c != null) c.SetSelected(false);
        selected.Clear();
        selectedReward = Reward.None;
    }

    //a edited
    void EliminateSelected()
    {
        if (selected.Count == 0)
            return;

        Reward reward = selectedReward;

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
        selectedReward = Reward.None;
        if (reward != Reward.None)
            score++;

        foreach (int c in touchedCols)
            Relayout(c);

        if (reward == Reward.Heal)
            ChangeHearts(1);
        else if (reward == Reward.Attack)
            attack += 5;
        else if (reward == Reward.AttackSpeed)
        {
            if (shadowEnemy == null)
            {
                Debug.LogWarning("Sword combo cleared, but BoardManager has no Shadow Enemy.", this);
                return;
            }

            shadowEnemy.TakeDamage(attack);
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

    public void WinBattle()
    {
        GameOver("YOU WIN");
    }
    
    //a edited
    void GameOver(string message = "GAME OVER")
    {
        if (gameOver)
            return;

        gameOver = true;
        ClearSelection();

        if (conveyor != null)
            conveyor.enabled = false;

        if (gameOverText != null)
            gameOverText.text = message;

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
        SetStartingHearts();
        gameOver = false;
        BeginLevel(0);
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
        if (levelTimerFill != null && levelDuration > 0f)
        {
            levelTimerFill.fillAmount = Mathf.Clamp01(levelTimeLeft / levelDuration);
        }
        if (demoInfoText == null)
            return;

        string timeLabel = Mathf.CeilToInt(levelTimeLeft) + "s";
        if (levelIndex == LevelCount - 1 && levelTimeLeft <= 0f)
            timeLabel = "Final level";

        string info =
            "<color=#56E8F0>ATK: " + attack + "</color>    " +
            "<color=#FFFFFF>SCORE: " + score + "</color>";

        if (demoInfoText.text != info)
            demoInfoText.text = info;
    }
    
    void SetStartingHearts()
    {
        health = 3;

        if (playerHeartDisplay != null)
            playerHeartDisplay.ResetHearts(health);
    }

    public void ChangeHearts(int amount)
    {
        if (gameOver)
            return;

        health = Mathf.Clamp(health + amount, 0, 15);

        if (playerHeartDisplay != null)
            playerHeartDisplay.ShowHearts(health);

        if (health == 0)
            GameOver();
    }

    string ShowPattern(string pattern)
    {
        string text = "";

        for (int i = 0; i < pattern.Length; i++)
        {
            if (i > 0)
                text += " ";

            if (pattern[i] == 'H')
                text += "RED";
            else if (pattern[i] == 'S')
                text += "BLUE";
            else if (pattern[i] == 'D')
                text += "GREEN";
        }

        return text;
    }
}