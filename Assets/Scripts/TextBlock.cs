using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class TextBlock : MonoBehaviour
{
	private TMP_Text text;

	private LayoutElement layout;

	private string seen;

	private void Awake()
	{
		text = GetComponent<TMP_Text>();
		layout = GetComponent<LayoutElement>();
	}

	private void OnEnable()
	{
		Fit();
	}

	private void OnRectTransformDimensionsChange()
	{
		Fit();
	}

	private void LateUpdate()
	{
		if (!(text == null) && !(text.text == seen))
		{
			Fit();
		}
	}

	private void Fit()
	{
		if (text == null)
		{
			text = GetComponent<TMP_Text>();
		}
		if (layout == null)
		{
			layout = GetComponent<LayoutElement>();
		}
		if (text == null || layout == null)
		{
			return;
		}
		seen = text.text;
		float num = text.fontSize * 1.35f;
		if (text.textWrappingMode == TextWrappingModes.NoWrap)
		{
			layout.minHeight = num;
			layout.preferredHeight = num;
			return;
		}
		float width = text.rectTransform.rect.width;
		float num2 = num;
		if (width > 8f)
		{
			num2 = text.GetPreferredValues(text.text, width, 0f).y;
		}
		if (num2 < num)
		{
			num2 = num;
		}
		if (!(Mathf.Abs(layout.preferredHeight - num2) < 0.5f))
		{
			layout.minHeight = num2;
			layout.preferredHeight = num2;
		}
	}
}
