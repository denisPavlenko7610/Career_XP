using UnityEngine;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class RoomDeskView
	{
		private const float SteamPeriod = 4.4f;

		private static readonly Vector2 Canvas = new Vector2(1350f, 990f);

		private readonly VisualElement _screen;
		private readonly VisualElement _cursor;
		private readonly VisualElement[] _steam = new VisualElement[3];
		private bool _isWorking;

		public RoomDeskView(VisualElement root)
		{
			_screen = RoomLayers.Add(root, "room-screen-light", new Rect(354f, 252f, 384f, 228f), Canvas);
			_cursor = RoomLayers.Add(root, "room-screen-cursor", new Rect(712f, 440f, 6f, 20f), Canvas);

			for (int index = 0; index < _steam.Length; index++)
			{
				_steam[index] = RoomLayers.Add(root, "room-steam", new Rect(806f + 12f * index, 446f, 12f, 40f), Canvas);
			}

			ShowStill();
		}

		public void SetWorking(bool isWorking)
		{
			_isWorking = isWorking;
		}

		public void Animate(float time)
		{
			_screen.style.opacity = _isWorking
				? 0.05f + 0.04f * RoomLayers.Wave(time, 0.9f)
				: 0.03f + 0.025f * RoomLayers.Wave(time, 5f);
			_cursor.style.opacity = Mathf.Repeat(time, _isWorking ? 0.5f : 1.1f) < (_isWorking ? 0.3f : 0.6f) ? 1f : 0f;

			for (int index = 0; index < _steam.Length; index++)
			{
				float progress = Mathf.Repeat(time / SteamPeriod + index / (float)_steam.Length, 1f);
				RoomLayers.Move(_steam[index], 45f * Mathf.Sin(progress * 7f + index), -160f * progress);
				RoomLayers.Resize(_steam[index], 0.5f + progress, 0.6f + 0.9f * progress);
				_steam[index].style.opacity = 0.22f * Mathf.Sin(progress * Mathf.PI);
			}
		}

		public void ShowStill()
		{
			_screen.style.opacity = 0f;
			_cursor.style.opacity = 1f;

			foreach (VisualElement steam in _steam)
			{
				steam.style.opacity = 0f;
			}
		}
	}
}
