using UnityEngine;
using UnityEngine.EventSystems;

internal sealed class BookIconPress : MonoBehaviour, IPointerDownHandler, IEventSystemHandler, IPointerUpHandler
{
	public void OnPointerDown(PointerEventData eventData)
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		((Component)this).transform.localScale = new Vector3(0.9f, 0.9f, 1f);
	}

	public void OnPointerUp(PointerEventData eventData)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		((Component)this).transform.localScale = Vector3.one;
	}
}
