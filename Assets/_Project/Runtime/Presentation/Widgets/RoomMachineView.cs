using UnityEngine;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class RoomMachineView
	{
		private const float IdleTurnsPerSecond = 0.12f;
		private const float WorkingTurnsPerSecond = 0.7f;
		private const int LightCount = 4;

		private static readonly Vector2 Canvas = new Vector2(360f, 660f);

		private readonly VisualElement _leftSpinner;
		private readonly VisualElement _rightSpinner;
		private readonly VisualElement[] _lights = new VisualElement[LightCount];
		private float _angle;
		private bool _isWorking;

		public RoomMachineView(VisualElement root)
		{
			_leftSpinner = RoomLayers.Add(root, "room-spinner", new Rect(70f, 110f, 100f, 100f), Canvas);
			_rightSpinner = RoomLayers.Add(root, "room-spinner", new Rect(190f, 110f, 100f, 100f), Canvas);

			for (int index = 0; index < LightCount; index++)
			{
				_lights[index] = RoomLayers.Add(root, "room-machine-light", new Rect(80f + 60f * index, 266f, 22f, 14f), Canvas);
				_lights[index].EnableInClassList("room-machine-light--second", index % 2 == 1);
			}

			ShowStill();
		}

		public void SetWorking(bool isWorking)
		{
			_isWorking = isWorking;
		}

		public void Animate(float time, float elapsed)
		{
			_angle = Mathf.Repeat(_angle + 360f * elapsed * (_isWorking ? WorkingTurnsPerSecond : IdleTurnsPerSecond), 360f);
			RoomLayers.Turn(_leftSpinner, _angle);
			RoomLayers.Turn(_rightSpinner, _angle);

			for (int index = 0; index < LightCount; index++)
			{
				float period = (_isWorking ? 0.5f : 2.1f) + 0.37f * index;
				_lights[index].style.opacity = Mathf.Repeat(time / period + 0.23f * index, 1f) < 0.6f ? 1f : 0.2f;
			}
		}

		public void ShowStill()
		{
			_angle = 0f;
			RoomLayers.Turn(_leftSpinner, 0f);
			RoomLayers.Turn(_rightSpinner, 0f);

			foreach (VisualElement light in _lights)
			{
				light.style.opacity = 1f;
			}
		}
	}
}
