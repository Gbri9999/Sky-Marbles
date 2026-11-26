using UnityEngine;
using UnityEngine.EventSystems;

public class WorldCarouselDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public WorldCarousel owner;
    public void OnBeginDrag(PointerEventData e) => owner.OnBeginDrag(e);
    public void OnDrag(PointerEventData e) => owner.OnDrag(e);
    public void OnEndDrag(PointerEventData e) => owner.OnEndDrag(e);
}
