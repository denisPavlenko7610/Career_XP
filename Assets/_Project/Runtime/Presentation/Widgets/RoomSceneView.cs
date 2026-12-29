using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class RoomSceneView : AnimatedElement
	{
		public const string ObjectPrefix = "room-object-";

		private const float NarrowWidth = 390f;
		private const float WideWidth = 640f;
		private const float DesignTop = 92f;
		private const float DesignBottom = 692f;
		private const float DesignFloor = 545f;
		private const float WideAspect = 0.8f;
		private const int DayStartHour = 6;
		private const int EveningStartHour = 17;
		private const int NightStartHour = 21;
		private const int SecondStageRankIndex = 3;
		private const int ThirdStageRankIndex = 6;

		private static readonly string[] Phases = { "day", "evening", "night" };

		private readonly VisualElement _wall;
		private readonly VisualElement _floor;
		private readonly VisualElement _shade;
		private readonly VisualElement _desk;
		private readonly VisualElement _decor;
		private readonly VisualElement _firstDiploma;
		private readonly VisualElement _secondDiploma;
		private readonly VisualElement _trophy;
		private readonly RoomWindowView _windowView;
		private readonly RoomDeskView _deskView;
		private readonly RoomMachineView _machineView;
		private readonly RoomHeroView _heroView;
		private readonly RoomCatView _catView;
		private readonly List<Placement> _placements = new List<Placement>();
		private float _topInset;
		private float _bottomInset;

		public RoomSceneView()
		{
			AddToClassList("room-scene");
			_wall = RoomLayers.Add(this, "room-wall");
			_floor = RoomLayers.Add(this, "room-floor");
			_shade = RoomLayers.Add(this, "room-shade");
			VisualElement window = AddPart("window", new Rect(-38f, -28f, 316f, 232f), new Vector3(38f, 120f, 0.72f), new Vector3(42f, 120f, 0.82f));
			VisualElement shelf = AddPart("shelf", new Rect(-4f, -10f, 180f, 72f), new Vector3(248f, 150f, 0.72f), new Vector3(420f, 138f, 0.85f));
			_trophy = RoomLayers.Add(shelf, "room-trophy", new Rect(130f, 2f, 34f, 34f), new Vector2(180f, 72f));
			AddPart("rug", new Rect(-170f, -26f, 340f, 52f), new Vector3(190f, 640f, 1f), new Vector3(320f, 640f, 1.5f));
			_decor = AddPart("decor", new Rect(-10f, -28f, 170f, 194f), new Vector3(268f, 222f, 0.68f), new Vector3(446f, 214f, 0.8f));
			_firstDiploma = AddPart("diploma", new Rect(0f, 0f, 38f, 33f), new Vector3(235f, 219f, 0.85f), new Vector3(412f, 206f, 1f));
			_secondDiploma = AddPart("diploma-second", new Rect(0f, 0f, 38f, 33f), new Vector3(274f, 219f, 0.85f), new Vector3(456f, 206f, 1f));
			_secondDiploma.AddToClassList("room-diploma");
			_firstDiploma.style.visibility = Visibility.Hidden;
			_secondDiploma.style.visibility = Visibility.Hidden;
			RoomLayers.Show(_trophy, false);
			VisualElement machine = AddPart("machine", new Rect(0f, 0f, 120f, 220f), new Vector3(92f, 336f, 1f), new Vector3(152f, 330f, 1.06f));
			_desk = AddPart("desk", new Rect(-80f, -90f, 450f, 330f), new Vector3(150f, 392f, 0.72f), new Vector3(270f, 345f, 0.95f));
			VisualElement hero = AddPart("hero", new Rect(-20f, -20f, 140f, 225f), new Vector3(196f, 452f, 0.62f), new Vector3(331f, 424f, 0.82f));
			AddPart("fridge", new Rect(-30f, -8f, 156f, 250f), new Vector3(18f, 374f, 0.78f), new Vector3(30f, 330f, 0.97f));
			AddPart("plant", new Rect(-20f, -32f, 125f, 180f), null, new Vector3(560f, 470f, 0.8f));
			VisualElement bed = AddPart("bed", new Rect(-45f, -28f, 390f, 170f), new Vector3(16f, 580f, 0.72f), new Vector3(40f, 560f, 0.85f));
			VisualElement cat = AddPart("cat", new Rect(-15f, -16f, 140f, 76f), new Vector3(262f, 622f, 0.8f), new Vector3(400f, 610f, 0.9f));
			_windowView = new RoomWindowView(window);
			_deskView = new RoomDeskView(_desk);
			_machineView = new RoomMachineView(machine);
			_heroView = new RoomHeroView(hero, bed);
			_catView = new RoomCatView(cat);
			RegisterCallback<GeometryChangedEvent>(change => Arrange());
			SetHour(DayStartHour);
		}

		public string Phase { get; private set; }

		public int Stage { get; private set; }

		public RoomPose Pose { get; private set; }

		public RoomCatState CatState
		{
			get { return _catView.State; }
		}

		public bool IsWide { get; private set; }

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

			ApplyFurniture(stage, stage);
		}

		public void SetLook(RoomLook look, bool hasPurchasedRug)
		{
			ApplyFurniture(look.DeskLevel, 0);
			_decor.EnableInClassList("room-decor--poster", look.HasPoster);
			_decor.EnableInClassList("room-decor--neon", look.HasNeonSign);
			_firstDiploma.style.visibility = look.Diplomas >= 1 ? Visibility.Visible : Visibility.Hidden;
			_secondDiploma.style.visibility = look.Diplomas >= 2 ? Visibility.Visible : Visibility.Hidden;
			RoomLayers.Show(_trophy, look.HasTrophy);
			EnableInClassList("room-finish--warm", look.Finish == RoomFinish.Warm);
			EnableInClassList("room-finish--light", look.Finish == RoomFinish.Light);
			EnableInClassList("room-look--purchased-rug", hasPurchasedRug);
		}

		private void ApplyFurniture(int desk, int decor)
		{
			for (int index = 1; index <= 2; index++)
			{
				_desk.EnableInClassList("room-desk--" + index, index == desk);
				_decor.EnableInClassList("room-decor--" + index, index == decor);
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
				_shade.EnableInClassList("room-shade--" + phase, phase == Phase);
			}

			_windowView.SetPhase(Phase, Phases);
		}

		public void SetPose(RoomPose pose)
		{
			if (Pose == pose)
			{
				return;
			}

			Pose = pose;
			_heroView.SetPose(pose);
			_deskView.SetWorking(pose == RoomPose.Working);
			_machineView.SetWorking(pose == RoomPose.Working);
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

		public void EnableCatPetting()
		{
			_catView.EnablePetting();
		}

		protected override void Animate(float time, float elapsed)
		{
			_windowView.Animate(time);
			_deskView.Animate(time);
			_machineView.Animate(time, elapsed);
			_heroView.Animate(time);
			_catView.Animate(time, elapsed);
		}

		protected override void ShowStill()
		{
			_windowView.ShowStill();
			_deskView.ShowStill();
			_machineView.ShowStill();
			_heroView.ShowStill();
			_catView.ShowStill();
		}

		private VisualElement AddPart(string partName, Rect bounds, Vector3? narrow, Vector3 wide)
		{
			VisualElement part = RoomLayers.Add(this, "room-" + partName);
			part.name = ObjectPrefix + partName;
			_placements.Add(new Placement(part, bounds, narrow, wide));

			return part;
		}

		private void Arrange()
		{
			float width = resolvedStyle.width;
			float height = resolvedStyle.height;

			if (float.IsNaN(width) || float.IsNaN(height) || width <= 0f || height <= 0f)
			{
				return;
			}

			float available = Mathf.Max(1f, height - _topInset - _bottomInset);
			IsWide = width / available > WideAspect;
			float designWidth = IsWide ? WideWidth : NarrowWidth;
			float designHeight = DesignBottom - DesignTop;
			float scale = Mathf.Min(width / designWidth, available / designHeight);
			float left = (width - designWidth * scale) * 0.5f;
			float top = _topInset + (available - designHeight * scale) * 0.5f - DesignTop * scale;
			float floor = top + DesignFloor * scale;
			_catView.SetRange(IsWide ? -110f : -130f, IsWide ? 60f : 5f);
			SetBounds(_wall, 0f, 0f, width, floor);
			SetBounds(_floor, 0f, floor - 1f, width, height - floor + 1f);
			SetBounds(_shade, 0f, 0f, width, height);

			foreach (Placement placement in _placements)
			{
				Vector3? anchor = IsWide ? placement.Wide : placement.Narrow;
				placement.Element.style.display = anchor.HasValue ? DisplayStyle.Flex : DisplayStyle.None;

				if (!anchor.HasValue)
				{
					continue;
				}

				float x = left + anchor.Value.x * scale;
				float y = top + anchor.Value.y * scale;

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
			public Placement(VisualElement element, Rect bounds, Vector3? narrow, Vector3 wide)
			{
				Element = element;
				Bounds = bounds;
				Narrow = narrow;
				Wide = wide;
			}

			public VisualElement Element { get; }

			public Rect Bounds { get; }

			public Vector3? Narrow { get; }

			public Vector3 Wide { get; }
		}
	}
}
