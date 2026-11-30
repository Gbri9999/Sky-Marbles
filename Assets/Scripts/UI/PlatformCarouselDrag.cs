using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class PlatformCarouselDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public SandboxSetupUI owner;
    public ScrollRect verticalList;
    private bool vertical;
    private float previousX;

    private float LocalX(PointerEventData e)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform,
            e.position, e.pressEventCamera, out Vector2 point);
        return point.x;
    }

    public void OnBeginDrag(PointerEventData e)
    {
        Vector2 delta = e.position - e.pressPosition;
        vertical = Mathf.Abs(delta.y) > Mathf.Abs(delta.x);
        previousX = LocalX(e);
        if (vertical) verticalList.OnBeginDrag(e);
        else owner.BeginPlatformDrag();
    }

    public void OnDrag(PointerEventData e)
    {
        if (vertical) { verticalList.OnDrag(e); return; }
        float current = LocalX(e);
        owner.DragPlatforms(current - previousX);
        previousX = current;
    }

    public void OnEndDrag(PointerEventData e)
    {
        if (vertical) verticalList.OnEndDrag(e);
        else owner.EndPlatformDrag();
    }
}
