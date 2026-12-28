using UnityEngine;
using UnityEngine.UIElements;

namespace CareerXP.Presentation
{
	public sealed class RoomCatView
	{
		public const string BodyName = "room-cat-body";

		private const float StandHeight = -22f;
		private const float WalkSpeed = 34f;
		private const float HeartSeconds = 1.8f;
		private const float TailFlickSeconds = 0.6f;
		private const int BehaviourSeed = 1970;

		private static readonly Vector2 Canvas = new Vector2(420f, 228f);
		private static readonly float[] LegPositions = { 100f, 150f, 240f, 280f };

		private readonly System.Random _random = new System.Random(BehaviourSeed);
		private readonly VisualElement _walker;
		private readonly VisualElement _figure;
		private readonly VisualElement _upper;
		private readonly VisualElement _tail;
		private readonly VisualElement _head;
		private readonly VisualElement _closedEyes;
		private readonly VisualElement _openEyes;
		private readonly VisualElement[] _legs = new VisualElement[LegPositions.Length];
		private readonly VisualElement[] _hearts = new VisualElement[3];
		private RoomCatState _state;
		private float _remaining;
		private float _offset;
		private float _target;
		private float _minimumOffset;
		private float _maximumOffset;
		private float _height;
		private float _heartTime = HeartSeconds;

		public RoomCatView(VisualElement root)
		{
			_walker = RoomLayers.Fill(root, "room-cat-walker");
			_walker.name = BodyName;
			_walker.pickingMode = PickingMode.Position;
			_figure = RoomLayers.Fill(_walker, "room-cat-figure");
			RoomLayers.Fill(_figure, "room-cat-shadow");

			for (int index = 0; index < _legs.Length; index++)
			{
				_legs[index] = RoomLayers.Add(_figure, "room-cat-leg", new Rect(LegPositions[index], 82f, 30f, 82f), Canvas);
				RoomLayers.SetPivot(_legs[index], 50f, 10f);
			}

			_upper = RoomLayers.Fill(_figure, "room-cat-upper");
			_tail = RoomLayers.Fill(_upper, "room-cat-tail");
			RoomLayers.Fill(_upper, "room-cat-body");
			_head = RoomLayers.Fill(_upper, "room-cat-head");
			_closedEyes = RoomLayers.Fill(_head, "room-cat-eyes-closed");
			_openEyes = RoomLayers.Fill(_head, "room-cat-eyes-open");
			RoomLayers.SetPivot(_figure, 47f, 50f);
			RoomLayers.SetPivot(_tail, 75.5f, 66f);
			RoomLayers.SetPivot(_upper, 50f, 71f);
			RoomLayers.SetPivot(_head, 26f, 62f);

			for (int index = 0; index < _hearts.Length; index++)
			{
				_hearts[index] = RoomLayers.Add(_walker, "room-heart", new Rect(70f + 46f * index, 6f, 44f, 40f), Canvas);
			}

			ShowStill();
		}

		public RoomCatState State
		{
			get { return _state; }
		}

		public void EnablePetting()
		{
			_walker.RegisterCallback<ClickEvent>(click => Pet());
		}

		public void SetRange(float minimumPercent, float maximumPercent)
		{
			_minimumOffset = minimumPercent;
			_maximumOffset = maximumPercent;
			_offset = Mathf.Clamp(_offset, minimumPercent, maximumPercent);
			_target = Mathf.Clamp(_target, minimumPercent, maximumPercent);
			RoomLayers.Move(_walker, _offset, 0f);
		}

		public void Pet()
		{
			_state = RoomCatState.Awake;
			_remaining = 4f;
			_heartTime = 0f;
			SetEyes(true);
		}

		public void Animate(float time, float elapsed)
		{
			_remaining -= elapsed;

			if (_state == RoomCatState.Walking)
			{
				_offset = Mathf.MoveTowards(_offset, _target, WalkSpeed * elapsed);

				if (Mathf.Approximately(_offset, _target))
				{
					Enter(RoomCatState.Awake);
				}
			}
			else if (_remaining <= 0f)
			{
				ChooseNext();
			}

			bool isWalking = _state == RoomCatState.Walking;
			bool isAsleep = _state == RoomCatState.Asleep;
			_height = Mathf.MoveTowards(_height, isWalking ? 1f : 0f, elapsed * 3f);
			float breath = 0.5f + 0.5f * RoomLayers.Wave(time, isAsleep ? 3.8f : 2.4f);
			RoomLayers.Move(_walker, _offset, 0f);
			RoomLayers.Move(_upper, 0f, _height * StandHeight + (isWalking ? 1.2f * RoomLayers.Wave(time, 0.32f) : 0f));
			RoomLayers.Resize(_upper, 1f, 1f + 0.035f * breath * (1f - _height));
			RoomLayers.Move(_head, 0f, isAsleep ? 1.2f * (1f - breath) : -2f);
			RoomLayers.Turn(_head, isAsleep ? 0f : 3f * RoomLayers.Wave(time, 3.1f));
			float tailSway = (isAsleep ? 3f : 7f) * RoomLayers.Wave(time, isAsleep ? 5f : 1.6f);
			float petProgress = Mathf.Clamp01(_heartTime / TailFlickSeconds);
			float tailFlick = 8f * (1f - petProgress) * RoomLayers.Wave(petProgress, 1f);
			RoomLayers.Turn(_tail, tailSway + tailFlick);

			for (int index = 0; index < _legs.Length; index++)
			{
				RoomLayers.Show(_legs[index], _height > 0.15f);
				RoomLayers.Resize(_legs[index], 1f, Mathf.Max(0.3f, _height));
				RoomLayers.Turn(_legs[index], isWalking ? 20f * RoomLayers.Wave(time, 0.64f, index % 2 == 0 ? 0f : 0.5f) : 0f);
			}

			if (!isAsleep)
			{
				SetEyes(Mathf.Repeat(time, 3.7f) > 0.16f);
			}

			AnimateHearts(elapsed);
		}

		public void ShowStill()
		{
			_state = RoomCatState.Asleep;
			_remaining = 7f;
			_offset = 0f;
			_height = 0f;
			_heartTime = HeartSeconds;
			SetEyes(false);
			RoomLayers.Move(_walker, 0f, 0f);
			RoomLayers.Resize(_figure, 1f, 1f);
			RoomLayers.Move(_upper, 0f, 0f);
			RoomLayers.Resize(_upper, 1f, 1f);
			RoomLayers.Move(_head, 0f, 0f);
			RoomLayers.Turn(_head, 0f);
			RoomLayers.Turn(_tail, 0f);

			foreach (VisualElement leg in _legs)
			{
				RoomLayers.Show(leg, false);
			}

			foreach (VisualElement heart in _hearts)
			{
				heart.style.opacity = 0f;
			}
		}

		private void ChooseNext()
		{
			if (_state == RoomCatState.Asleep)
			{
				Enter(RoomCatState.Awake);

				return;
			}

			_target = Mathf.Lerp(_minimumOffset, _maximumOffset, (float)_random.NextDouble());
			bool canWalk = Mathf.Abs(_target - _offset) > 25f;
			Enter(canWalk && _random.NextDouble() < 0.65d ? RoomCatState.Walking : RoomCatState.Asleep);
		}

		private void Enter(RoomCatState state)
		{
			_state = state;
			float spread = (float)_random.NextDouble();
			_remaining = state == RoomCatState.Asleep ? 9f + 10f * spread : 2.5f + 3f * spread;
			SetEyes(state != RoomCatState.Asleep);

			if (state == RoomCatState.Walking)
			{
				RoomLayers.Resize(_figure, _target < _offset ? 1f : -1f, 1f);
			}
		}

		private void SetEyes(bool open)
		{
			RoomLayers.Show(_openEyes, open);
			RoomLayers.Show(_closedEyes, !open);
		}

		private void AnimateHearts(float elapsed)
		{
			if (_heartTime >= HeartSeconds)
			{
				return;
			}

			_heartTime = Mathf.Min(HeartSeconds, _heartTime + elapsed);

			for (int index = 0; index < _hearts.Length; index++)
			{
				float progress = Mathf.Clamp01(_heartTime * 1.5f / HeartSeconds - 0.25f * index);
				RoomLayers.Move(_hearts[index], 25f * Mathf.Sin(progress * 6f + index), -190f * progress);
				_hearts[index].style.opacity = progress >= 1f ? 0f : Mathf.Sin(progress * Mathf.PI);
			}
		}
	}
}
