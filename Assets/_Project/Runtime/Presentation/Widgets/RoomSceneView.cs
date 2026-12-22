using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class RoomSceneView : VisualElement
	{
		public const string ObjectPrefix = "room-object-";

		private const float PortraitWidth = 390f;
		private const float PortraitTop = 92f;
		private const float PortraitBottom = 692f;
		private const float PortraitFloor = 545f;
		private const float LandscapeWidth = 1280f;
		private const float LandscapeTop = 76f;
		private const float LandscapeBottom = 646f;
		private const float LandscapeFloor = 566f;
		private const int DayStartHour = 6;
		private const int EveningStartHour = 17;
		private const int NightStartHour = 21;
		private const int SecondStageRankIndex = 3;
		private const int ThirdStageRankIndex = 6;

		private static readonly string[] Phases = { "day", "evening", "night" };

		private readonly VisualElement _wall;
		private readonly VisualElement _floor;
		private readonly VisualElement _window;
		private readonly VisualElement _desk;
		private readonly VisualElement _decor;
		private readonly List<Placement> _placements = new List<Placement>();
		private float _topInset;
		private float _bottomInset;

		public RoomSceneView()
		{
			AddToClassList("room-scene");
			_wall = CreateLayer("room-wall");
			_floor = CreateLayer("room-floor");
			_window = AddPart("window", new Rect(-38f, -28f, 316f, 232f), new Vector3(38f, 120f, 0.72f), new Vector3(500f, 110f, 1.05f));
			AddPart("shelf", new Rect(-4f, -10f, 180f, 72f), new Vector3(248f, 150f, 0.72f), new Vector3(860f, 150f, 1f));
			AddPart("rug", new Rect(-170f, -26f, 340f, 52f), new Vector3(190f, 640f, 1f), new Vector3(690f, 612f, 1.4f));
			_decor = AddPart("decor", new Rect(-10f, -28f, 170f, 194f), new Vector3(268f, 222f, 0.68f), new Vector3(262f, 140f, 1.1f));
			_desk = AddPart("desk", new Rect(-80f, -90f, 450f, 330f), new Vector3(150f, 392f, 0.72f), new Vector3(800f, 330f, 1.15f));
			AddPart("hero", new Rect(-20f, -20f, 140f, 225f), new Vector3(196f, 452f, 0.62f), new Vector3(880f, 410f, 1.02f));
			AddPart("fridge", new Rect(-30f, -8f, 156f, 250f), new Vector3(18f, 374f, 0.78f), new Vector3(60f, 320f, 1.12f));
			AddPart("plant", new Rect(-20f, -32f, 125f, 180f), null, new Vector3(1190f, 430f, 1f));
			AddPart("bed", new Rect(-45f, -28f, 390f, 170f), new Vector3(16f, 580f, 0.72f), new Vector3(250f, 440f, 1.22f));
			AddPart("cat", new Rect(-15f, -16f, 140f, 76f), new Vector3(262f, 622f, 0.8f), new Vector3(660f, 572f, 1f));
			RegisterCallback<GeometryChangedEvent>(change => Arrange());
			SetHour(DayStartHour);
		}

		public string Phase { get; private set; }

		public int Stage { get; private set; }

		public static int GetStage(int rankIndex)
		{
			if (rankIndex >= ThirdStageRankIndex)
			{
				return 2;
			}

			return rankIndex >= SecondStageRankIndex ? 1 : 0;
		}

		public void SetStage(int stage)
		{
			Stage = stage;

			for (int index = 1; index <= 2; index++)
			{
				_desk.EnableInClassList("room-desk--" + index, index == stage);
				_decor.EnableInClassList("room-decor--" + index, index == stage);
			}
		}

		public static string GetPhase(int hour)
		{
			if (hour >= NightStartHour || hour < DayStartHour)
			{
				return Phases[2];
			}

			return hour >= EveningStartHour ? Phases[1] : Phases[0];
		}

		public void SetHour(int hour)
		{
			Phase = GetPhase(hour);

			foreach (string phase in Phases)
			{
				_wall.EnableInClassList("room-wall--" + phase, phase == Phase);
				_window.EnableInClassList("room-window--" + phase, phase == Phase);
			}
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
			_placements.Add(new Placement(marker, Rect.zero, portrait, landscape));
		}

		private VisualElement AddPart(string partName, Rect bounds, Vector3? portrait, Vector3 landscape)
		{
			VisualElement part = CreateLayer("room-" + partName);
			part.name = ObjectPrefix + partName;
			_placements.Add(new Placement(part, bounds, portrait, landscape));

			return part;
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
			SetBounds(_wall, 0f, 0f, width, floor);
			SetBounds(_floor, 0f, floor - 1f, width, height - floor + 1f);

			foreach (Placement placement in _placements)
			{
				Vector3? anchor = isPortrait ? placement.Portrait : placement.Landscape;
				placement.Element.style.display = anchor.HasValue ? DisplayStyle.Flex : DisplayStyle.None;

				if (!anchor.HasValue)
				{
					continue;
				}

				float x = left + anchor.Value.x * scale;
				float y = top + anchor.Value.y * scale;

				if (placement.Bounds.width <= 0f)
				{
					placement.Element.style.left = x;
					placement.Element.style.top = y;

					continue;
				}

				float partScale = anchor.Value.z * scale;
				SetBounds(
					placement.Element,
					x + placement.Bounds.x * partScale,
					y + placement.Bounds.y * partScale,
					placement.Bounds.width * partScale,
					placement.Bounds.height * partScale);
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
			public Placement(VisualElement element, Rect bounds, Vector3? portrait, Vector3? landscape)
			{
				Element = element;
				Bounds = bounds;
				Portrait = portrait;
				Landscape = landscape;
			}

			public VisualElement Element { get; }

			public Rect Bounds { get; }

			public Vector3? Portrait { get; }

			public Vector3? Landscape { get; }
		}
	}
}
