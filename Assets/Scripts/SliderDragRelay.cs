using UnityEngine;
using UnityEngine.EventSystems;

public sealed class SliderDragRelay : MonoBehaviour, IPointerDownHandler, IEventSystemHandler, IPointerUpHandler
{
	public bool Dragging;

	public void OnPointerDown(PointerEventData eventData)
	{
		Dragging = true;
	}

	public void OnPointerUp(PointerEventData eventData)
	{
		Dragging = false;
	}

	private void OnDisable()
	{
		Dragging = false;
	}
}
