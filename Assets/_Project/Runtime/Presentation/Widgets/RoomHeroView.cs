using UnityEngine;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class RoomHeroView
	{
		private const float NodPeriod = 9f;
		private const float NodDuration = 0.09f;

		private static readonly Vector2 BedCanvas = new Vector2(1170f, 510f);

		private readonly VisualElement _body;
		private readonly VisualElement _leftArm;
		private readonly VisualElement _rightArm;
		private readonly VisualElement _head;
		private readonly VisualElement _sleeper;
		private readonly VisualElement[] _dreams = new VisualElement[3];
		private RoomPose _pose;

		public RoomHeroView(VisualElement root, VisualElement bed)
		{
			_body = RoomLayers.Fill(root, "room-hero-body");
			_leftArm = RoomLayers.Fill(root, "room-hero-arm-left");
			_rightArm = RoomLayers.Fill(root, "room-hero-arm-right");
			RoomLayers.Fill(root, "room-hero-chair");
			_head = RoomLayers.Fill(root, "room-hero-head");
			_sleeper = RoomLayers.Fill(bed, "room-sleeper");
			RoomLayers.SetPivot(_body, 50f, 66f);
			RoomLayers.SetPivot(_head, 50f, 30f);

			for (int index = 0; index < _dreams.Length; index++)
			{
				_dreams[index] = RoomLayers.Add(bed, "room-dream", new Rect(420f, 70f, 60f, 60f), BedCanvas);
			}

			SetPose(RoomPose.Idle);
		}

		public void SetPose(RoomPose pose)
		{
			_pose = pose;
			bool isSleeping = pose == RoomPose.Sleeping;
			RoomLayers.Show(_body, !isSleeping);
			RoomLayers.Show(_leftArm, !isSleeping);
			RoomLayers.Show(_rightArm, !isSleeping);
			RoomLayers.Show(_head, !isSleeping);
			RoomLayers.Show(_sleeper, isSleeping);

			foreach (VisualElement dream in _dreams)
			{
				RoomLayers.Show(dream, isSleeping);
			}

			ShowStill();
		}

		public void Animate(float time)
		{
			if (_pose == RoomPose.Sleeping)
			{
				AnimateDreams(time);

				return;
			}

			bool isWorking = _pose == RoomPose.Working;
			float breath = 0.5f + 0.5f * RoomLayers.Wave(time, isWorking ? 2.8f : 4.2f);
			float beat = Mathf.Repeat(time / NodPeriod, 1f);
			float nod = beat < NodDuration ? Mathf.Sin(beat / NodDuration * Mathf.PI) : 0f;
			RoomLayers.Resize(_body, 1f, 1f + 0.012f * breath);
			RoomLayers.Move(_head, 0f, -0.45f * breath + 1.1f * nod);
			RoomLayers.Turn(_head, isWorking ? 1.2f * RoomLayers.Wave(time, 3.4f) : 2.4f * RoomLayers.Wave(time, 7.3f));
			float effort = isWorking ? 1f : Mathf.Max(0f, RoomLayers.Wave(time, 11f));
			float speed = isWorking ? 0.24f : 0.4f;
			RoomLayers.Move(_leftArm, 0f, -0.8f * effort * Mathf.Max(0f, RoomLayers.Wave(time, speed)));
			RoomLayers.Move(_rightArm, 0f, -0.8f * effort * Mathf.Max(0f, RoomLayers.Wave(time, speed, 0.5f)));
		}

		public void ShowStill()
		{
			RoomLayers.Resize(_body, 1f, 1f);
			RoomLayers.Move(_head, 0f, 0f);
			RoomLayers.Turn(_head, 0f);
			RoomLayers.Move(_leftArm, 0f, 0f);
			RoomLayers.Move(_rightArm, 0f, 0f);

			for (int index = 0; index < _dreams.Length; index++)
			{
				PlaceDream(_dreams[index], 0.2f + 0.3f * index);
			}
		}

		private void AnimateDreams(float time)
		{
			for (int index = 0; index < _dreams.Length; index++)
			{
				PlaceDream(_dreams[index], Mathf.Repeat(time / 3.6f + index / (float)_dreams.Length, 1f));
			}
		}

		private static void PlaceDream(VisualElement dream, float progress)
		{
			RoomLayers.Move(dream, 90f * progress + 18f * Mathf.Sin(progress * 9f), -220f * progress);
			RoomLayers.Resize(dream, 0.5f + 0.7f * progress, 0.5f + 0.7f * progress);
			dream.style.opacity = Mathf.Sin(progress * Mathf.PI);
		}
	}
}
