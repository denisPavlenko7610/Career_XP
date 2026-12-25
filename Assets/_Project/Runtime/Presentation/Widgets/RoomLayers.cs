using UnityEngine;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public static class RoomLayers
	{
		public static VisualElement Add(VisualElement parent, string className)
		{
			VisualElement layer = new VisualElement();
			layer.AddToClassList("room-layer");
			layer.AddToClassList(className);
			layer.pickingMode = PickingMode.Ignore;
			parent.Add(layer);

			return layer;
		}

		public static VisualElement Add(VisualElement parent, string className, Rect bounds, Vector2 canvas)
		{
			VisualElement layer = Add(parent, className);
			layer.usageHints = UsageHints.DynamicTransform;
			layer.style.left = Length.Percent(100f * bounds.x / canvas.x);
			layer.style.top = Length.Percent(100f * bounds.y / canvas.y);
			layer.style.width = Length.Percent(100f * bounds.width / canvas.x);
			layer.style.height = Length.Percent(100f * bounds.height / canvas.y);

			return layer;
		}

		public static VisualElement Fill(VisualElement parent, string className)
		{
			return Add(parent, className, new Rect(0f, 0f, 1f, 1f), Vector2.one);
		}

		public static void SetPivot(VisualElement layer, float xPercent, float yPercent)
		{
			layer.style.transformOrigin = new TransformOrigin(Length.Percent(xPercent), Length.Percent(yPercent));
		}

		public static void Move(VisualElement layer, float xPercent, float yPercent)
		{
			layer.style.translate = new Translate(Length.Percent(xPercent), Length.Percent(yPercent));
		}

		public static void Turn(VisualElement layer, float degrees)
		{
			layer.style.rotate = new Rotate(Angle.Degrees(degrees));
		}

		public static void Resize(VisualElement layer, float x, float y)
		{
			layer.style.scale = new Scale(new Vector2(x, y));
		}

		public static void Show(VisualElement layer, bool visible)
		{
			layer.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
		}

		public static float Wave(float time, float period, float phase = 0f)
		{
			return Mathf.Sin((time / period + phase) * Mathf.PI * 2f);
		}
	}
}
