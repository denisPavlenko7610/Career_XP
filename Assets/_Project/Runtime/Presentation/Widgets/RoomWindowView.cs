using UnityEngine;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class RoomWindowView
	{
		private const float CurtainStretch = 0.04f;

		private static readonly Vector2 Canvas = new Vector2(948f, 696f);
		private static readonly Vector2 SkyCanvas = new Vector2(651f, 540f);
		private static readonly Rect SkyBounds = new Rect(150f, 84f, 651f, 540f);

		private static readonly Vector3[] Clouds =
		{
			new Vector3(60f, 70f, 1f),
			new Vector3(330f, 150f, 0.7f),
			new Vector3(560f, 40f, 0.85f)
		};

		private static readonly Vector2[] Stars =
		{
			new Vector2(48f, 246f),
			new Vector2(153f, 207f),
			new Vector2(258f, 168f),
			new Vector2(363f, 129f),
			new Vector2(468f, 90f),
			new Vector2(573f, 51f)
		};

		private static readonly Vector2[] Lights =
		{
			new Vector2(224f, 377f),
			new Vector2(254f, 533f),
			new Vector2(410f, 368f),
			new Vector2(440f, 446f),
			new Vector2(590f, 389f),
			new Vector2(620f, 428f),
			new Vector2(590f, 506f),
			new Vector2(740f, 458f)
		};

		private readonly VisualElement _sky;
		private readonly VisualElement _front;
		private readonly VisualElement _leftCurtain;
		private readonly VisualElement _rightCurtain;
		private readonly VisualElement[] _clouds = new VisualElement[Clouds.Length];
		private readonly VisualElement[] _stars = new VisualElement[Stars.Length];
		private readonly VisualElement[] _lights = new VisualElement[Lights.Length];

		public RoomWindowView(VisualElement root)
		{
			_sky = RoomLayers.Add(root, "room-sky", SkyBounds, Canvas);

			for (int index = 0; index < Stars.Length; index++)
			{
				_stars[index] = RoomLayers.Add(_sky, "room-star", new Rect(Stars[index].x - 8f, Stars[index].y - 8f, 16f, 16f), SkyCanvas);
			}

			for (int index = 0; index < Clouds.Length; index++)
			{
				Vector3 cloud = Clouds[index];
				_clouds[index] = RoomLayers.Add(_sky, "room-cloud", new Rect(0f, cloud.y, 168f * cloud.z, 54f * cloud.z), SkyCanvas);
			}

			_front = RoomLayers.Fill(root, "room-window-front");

			for (int index = 0; index < Lights.Length; index++)
			{
				_lights[index] = RoomLayers.Add(root, "room-city-light", new Rect(Lights[index].x, Lights[index].y, 14f, 20f), Canvas);
			}

			_leftCurtain = RoomLayers.Add(root, "room-curtain-left", new Rect(36f, 36f, 150f, 624f), Canvas);
			_rightCurtain = RoomLayers.Add(root, "room-curtain-right", new Rect(762f, 36f, 150f, 624f), Canvas);
			RoomLayers.SetPivot(_leftCurtain, 0f, 0f);
			RoomLayers.SetPivot(_rightCurtain, 100f, 0f);
			ShowStill();
		}

		public void SetPhase(string phase, string[] phases)
		{
			foreach (string candidate in phases)
			{
				_sky.EnableInClassList("room-sky--" + candidate, candidate == phase);
				_front.EnableInClassList("room-window-front--" + candidate, candidate == phase);
			}

			bool isNight = phase == phases[2];
			bool isDay = phase == phases[0];

			foreach (VisualElement star in _stars)
			{
				RoomLayers.Show(star, isNight);
			}

			foreach (VisualElement light in _lights)
			{
				RoomLayers.Show(light, !isDay);
			}

			foreach (VisualElement cloud in _clouds)
			{
				cloud.style.opacity = isDay ? 0.9f : isNight ? 0.12f : 0.3f;
			}
		}

		public void Animate(float time)
		{
			for (int index = 0; index < _clouds.Length; index++)
			{
				MoveCloud(index, time * (5f + 2f * index));
			}

			for (int index = 0; index < _stars.Length; index++)
			{
				_stars[index].style.opacity = 0.5f + 0.5f * RoomLayers.Wave(time, 2.6f + 0.7f * index, 0.17f * index);
			}

			for (int index = 0; index < _lights.Length; index++)
			{
				_lights[index].style.opacity = RoomLayers.Wave(time, 19f + 5f * index, 0.13f * index) > 0.55f ? 1f : 0f;
			}

			float breeze = 0.5f + 0.35f * RoomLayers.Wave(time, 6.5f) + 0.15f * RoomLayers.Wave(time, 2.9f);
			RoomLayers.Resize(_leftCurtain, 1f + CurtainStretch * breeze, 1f);
			RoomLayers.Resize(_rightCurtain, 1f + CurtainStretch * (1f - breeze), 1f);
		}

		public void ShowStill()
		{
			for (int index = 0; index < _clouds.Length; index++)
			{
				MoveCloud(index, 0f);
			}

			foreach (VisualElement star in _stars)
			{
				star.style.opacity = 0f;
			}

			foreach (VisualElement light in _lights)
			{
				light.style.opacity = 0f;
			}

			RoomLayers.Resize(_leftCurtain, 1f, 1f);
			RoomLayers.Resize(_rightCurtain, 1f, 1f);
		}

		private void MoveCloud(int index, float distance)
		{
			float width = 168f * Clouds[index].z;
			float left = Mathf.Repeat(Clouds[index].x + width + distance, SkyCanvas.x + width) - width;
			RoomLayers.Move(_clouds[index], 100f * left / width, 0f);
		}
	}
}
