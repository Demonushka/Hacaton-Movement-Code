using UnityEngine;
using UnityEngine.EventSystems;

internal sealed class BookIconPress : MonoBehaviour, IPointerDownHandler, IEventSystemHandler, IPointerUpHandler
{
	private float target = 1f;

	public void OnPointerDown(PointerEventData eventData)
	{
		target = 0.94f;
	}

	public void OnPointerUp(PointerEventData eventData)
	{
		target = 1f;
	}

	private void Update()
	{
		float next = Mathf.Lerp(transform.localScale.x, target, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
		transform.localScale = new Vector3(next, next, 1f);
	}
}
