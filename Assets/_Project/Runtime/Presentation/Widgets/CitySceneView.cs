using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class CitySceneView : VisualElement
	{
		public const string ObjectPrefix = "city-object-";

		private const float PortraitWidth = 390f;
		private const float PortraitTop = 110f;
		private const float PortraitBottom = 650f;
		private const float PortraitRow = 340f;
		private const float PortraitFloor = 565f;
		private const float LandscapeWidth = 1280f;
		private const float LandscapeTop = 150f;
		private const float LandscapeBottom = 620f;
		private const float LandscapeFloor = 520f;
		private const float RoadHeight = 62f;

		private readonly VisualElement _sky;
		private readonly VisualElement _row;
		private readonly VisualElement _floor;
		private readonly List<Placement> _placements = new List<Placement>();
		private float _topInset;
		private float _bottomInset;

		public CitySceneView()
		{
			AddToClassList("room-scene");
			_sky = CreateLayer("city-sky");
			_row = CreateLayer("city-road");
			_floor = CreateLayer("city-road");
			AddBuilding("bank", new Vector2(180f, 180f), new Vector3(100f, PortraitRow, 0.95f), new Vector3(190f, LandscapeFloor, 1.35f));
			AddBuilding("house", new Vector2(142f, 220f), new Vector3(292f, PortraitRow, 0.9f), new Vector3(490f, LandscapeFloor, 1.35f));
			AddBuilding("shop", new Vector2(168f, 124f), new Vector3(100f, PortraitFloor, 0.95f), new Vector3(790f, LandscapeFloor, 1.35f));
			AddBuilding("garage", new Vector2(168f, 110f), new Vector3(292f, PortraitFloor, 0.95f), new Vector3(1090f, LandscapeFloor, 1.35f));
			RegisterCallback<GeometryChangedEvent>(change => Arrange());
		}

		public void SetInsets(float top, float bottom)
		{
			if (Mathf.Approximately(_topInset, top) && Mathf.Approximately(_bottomInset, bottom))
			{
				return;
			}

			_topInset = top;
			_bottomInset = bottom;
			Arrange();
		}

		public void MakeInteractive(string partName, Action clicked)
		{
			VisualElement part = this.Q<VisualElement>(ObjectPrefix + partName);
			part.pickingMode = PickingMode.Position;
			part.RegisterCallback<ClickEvent>(click => clicked());
		}

		public void AddMarker(VisualElement marker, Vector2 portrait, Vector2 landscape)
		{
			marker.style.position = Position.Absolute;
			marker.style.translate = new Translate(Length.Percent(-50f), Length.Percent(-50f));
			Add(marker);
			_placements.Add(new Placement(marker, Vector2.zero, portrait, landscape));
		}

		private void AddBuilding(string partName, Vector2 size, Vector3 portrait, Vector3 landscape)
		{
			VisualElement part = CreateLayer("city-" + partName);
			part.name = ObjectPrefix + partName;
			_placements.Add(new Placement(part, size, portrait, landscape));
		}

		private VisualElement CreateLayer(string className)
		{
			VisualElement layer = new VisualElement();
			layer.AddToClassList("room-layer");
			layer.AddToClassList(className);
			layer.pickingMode = PickingMode.Ignore;
			Add(layer);

			return layer;
		}

		private void Arrange()
		{
			float width = resolvedStyle.width;
			float height = resolvedStyle.height;

			if (float.IsNaN(width) || float.IsNaN(height) || width <= 0f || height <= 0f)
			{
				return;
			}

			bool isPortrait = width < height;
			float designWidth = isPortrait ? PortraitWidth : LandscapeWidth;
			float designTop = isPortrait ? PortraitTop : LandscapeTop;
			float designHeight = (isPortrait ? PortraitBottom : LandscapeBottom) - designTop;
			float available = Mathf.Max(1f, height - _topInset - _bottomInset);
			float scale = Mathf.Min(width / designWidth, available / designHeight);
			float left = (width - designWidth * scale) * 0.5f;
			float top = _topInset + (available - designHeight * scale) * 0.5f - designTop * scale;
			float floor = top + (isPortrait ? PortraitFloor : LandscapeFloor) * scale;
			SetBounds(_sky, 0f, 0f, width, floor);
			SetBounds(_floor, 0f, floor - 1f, width, height - floor + 1f);
			_row.style.display = isPortrait ? DisplayStyle.Flex : DisplayStyle.None;
			SetBounds(_row, 0f, top + PortraitRow * scale - 1f, width, RoadHeight * scale);

			foreach (Placement placement in _placements)
			{
				Vector3 anchor = isPortrait ? placement.Portrait : placement.Landscape;
				float x = left + anchor.x * scale;
				float y = top + anchor.y * scale;

				if (placement.Size == Vector2.zero)
				{
					placement.Element.style.left = x;
					placement.Element.style.top = y;

					continue;
				}

				float partWidth = placement.Size.x * anchor.z * scale;
				float partHeight = placement.Size.y * anchor.z * scale;
				SetBounds(placement.Element, x - partWidth * 0.5f, y - partHeight, partWidth, partHeight);
			}
		}

		private static void SetBounds(VisualElement element, float left, float top, float width, float height)
		{
			element.style.left = left;
			element.style.top = top;
			element.style.width = width;
			element.style.height = height;
		}

		private readonly struct Placement
		{
			public Placement(VisualElement element, Vector2 size, Vector3 portrait, Vector3 landscape)
			{
				Element = element;
				Size = size;
				Portrait = portrait;
				Landscape = landscape;
			}

			public VisualElement Element { get; }

			public Vector2 Size { get; }

			public Vector3 Portrait { get; }

			public Vector3 Landscape { get; }
		}
	}
}
