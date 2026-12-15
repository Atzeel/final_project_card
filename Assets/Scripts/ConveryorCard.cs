using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(CanvasGroup))]
public class ConveyorCard : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public int cardType;

    public bool IsDragging { get; private set; }
    public Vector2 TrackPosition { get; private set; }

    private RectTransform rect;
    private CanvasGroup group;
    private CardConveyor conveyor;
    private Vector2 mouseOffset;

    void Awake()
    {
        rect = GetComponent<RectTransform>();
        group = GetComponent<CanvasGroup>();
    }

    public void Setup(CardConveyor owner, Vector2 position)
    {
        rect = GetComponent<RectTransform>();
        group = GetComponent<CanvasGroup>();

        conveyor = owner;
        SetPosition(position);

        gameObject.SetActive(true);
    }

    public void SetPosition(Vector2 position)
    {
        TrackPosition = position;
        rect.anchoredPosition = position;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        IsDragging = true;

        transform.SetAsLastSibling();
        group.blocksRaycasts = false;

        RectTransform parent = rect.parent as RectTransform;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parent,
            eventData.position,
            eventData.pressEventCamera,
            out Vector2 mousePosition
        );

        mouseOffset = rect.anchoredPosition - mousePosition;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!IsDragging)
            return;

        RectTransform parent = rect.parent as RectTransform;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parent,
            eventData.position,
            eventData.pressEventCamera,
            out Vector2 mousePosition))
        {
            rect.anchoredPosition = mousePosition + mouseOffset;
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!IsDragging)
            return;

        IsDragging = false;
        group.blocksRaycasts = true;

        if (conveyor == null)
            return;

        bool accepted = false;

        if (conveyor.board != null && Camera.main != null)
        {
            Ray ray = Camera.main.ScreenPointToRay(eventData.position);
            Plane boardPlane = new Plane(Vector3.forward, Vector3.zero);

            if (boardPlane.Raycast(ray, out float distance))
            {
                Vector3 dropPosition = ray.GetPoint(distance);

                accepted = conveyor.board.TryReceiveCard(
                    (CardType)cardType,
                    dropPosition
                );
            }
        }

        if (accepted)
        {
            //erase the card in header that's being put in board
            ReleaseFromConveyor();
            Destroy(gameObject);
        }
        else
        {
            //if not place then back to header
            rect.anchoredPosition = TrackPosition;
            conveyor.RestoreStackOrder();
        }
    }

    public void ReleaseFromConveyor()
    {
        if (conveyor == null)
            return;

        conveyor.RemoveCard(this);
        conveyor = null;
    }

    void OnDestroy()
    {
        if (conveyor != null)
            conveyor.RemoveCard(this);
    }
}