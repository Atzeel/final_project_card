using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

public enum CardType { Heart, Star, Diamond }

[RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
public class Card : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
{
    public CardType Type { get; private set; }
    public bool InColumn { get; set; }
    public int TraySlot { get; set; } = -1;
    public Vector3 HomePos { get; set; }

    public float moveSpeed = 8f;

    [Header("erasing juice")]
    //magnify little
    public float popUpScale = 1.25f;
    //time uses in magnify
    public float popUpTime = 0.08f;
    //time uses in shrinking
    public float popShrinkTime = 0.14f;
    
    BoardManager board;
    SpriteRenderer sr;
    SpriteRenderer highlightSr;
    Sprite highlightFrame;

    Vector3 target;
    bool moving;
    bool dragging;
    Vector3 dragOffset;
    int baseOrder;

    public void Init(CardType type, Sprite face, Sprite frame, BoardManager owner)
    {
        Type = type;
        board = owner;
        highlightFrame = frame;

        sr = GetComponent<SpriteRenderer>();
        sr.sprite = face;

        var box = GetComponent<BoxCollider2D>();
        box.size = face.bounds.size;

        //red filter when selected
        if (frame != null)
        {
            var go = new GameObject("Highlight");
            go.transform.SetParent(transform, false);
            highlightSr = go.AddComponent<SpriteRenderer>();
            highlightSr.sprite = frame;
            highlightSr.color = Color.red;
            go.SetActive(false);
        }
        SetOrder(0);
    }

    public void SetOrder(int order)
    {
        baseOrder = order;
        sr.sortingOrder = order;
        if (highlightSr != null) highlightSr.sortingOrder = order + 1;
    }

    public void SetSelected(bool selected)
    {
        if (highlightSr != null) highlightSr.gameObject.SetActive(selected);
        else sr.color = selected ? new Color(1f, 0.45f, 0.45f) : Color.white;
    }

    public void MoveTo(Vector3 worldPos)
    {
        target = worldPos;
        moving = true;
    }

    void Update()
    {
        if (!moving || dragging) return;
        transform.position = Vector3.MoveTowards(transform.position, target, moveSpeed * Time.deltaTime);
        if ((transform.position - target).sqrMagnitude < 1e-6f) moving = false;
    }

    Vector3 ScreenToWorld(Vector2 screen)
    {
        var cam = Camera.main;
        var p = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z));
        p.z = 0;
        return p;
    }

    //erasing juice
    public void PlayPop(float delay = 0f)
    {
        GetComponent<Collider2D>().enabled = false;
        moving = false;
        SetOrder(2000);
        StartCoroutine(PopRoutine(delay));
    }

    IEnumerator PopRoutine(float delay)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);

        Vector3 baseScale = transform.localScale;

        //stage 1: magnify
        for (float t = 0; t < popUpTime; t += Time.deltaTime)
        {
            float k = 1f - Mathf.Pow(1f - t / popUpTime, 2f);
            transform.localScale = baseScale * Mathf.Lerp(1f, popUpScale, k);
            yield return null;
        }

        //2:shrinking
        for (float t = 0; t < popShrinkTime; t += Time.deltaTime)
        {
            float k = t / popShrinkTime;
            k = k * k;
            transform.localScale = baseScale * Mathf.Lerp(popUpScale, 0f, k);
            yield return null;
        }

        Destroy(gameObject);
    }

    //dragging
    public void OnBeginDrag(PointerEventData e)
    {
        //if already in slot then cant drag
        if (InColumn) return;
        dragging = true;
        moving = false;
        dragOffset = transform.position - ScreenToWorld(e.position);
        SetOrder(1000);
    }

    public void OnDrag(PointerEventData e)
    {
        if (!dragging) return;
        transform.position = ScreenToWorld(e.position) + dragOffset;
    }

    public void OnEndDrag(PointerEventData e)
    {
        if (!dragging) return;
        dragging = false;
        if (!board.TryDrop(this))
        {
            SetOrder(0);
            //if not drag in slot, then go back to header
            MoveTo(HomePos);
        }
    }

    //click
    public void OnPointerClick(PointerEventData e)
    {
        if (e.dragging) return;
        if (InColumn) board.OnCardClicked(this);
    }
}