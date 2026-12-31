using System;
using LifeSim.Application.Simulation;
using LifeSim.Application.Text;
using LifeSim.Presentation.Cameras;
using LifeSim.Presentation.UI.Common;
using LifeSim.Presentation.UI.Interaction;
using UnityEngine.UIElements;
using RD.DependencyInjection;

namespace LifeSim.Presentation.UI.Onboarding
{
	public sealed class FirstRunHintsView : IStartable, ITickable, IDisposable
	{
		private const string HiddenClass = "hidden";
		private const string SkipKey = "onboarding.skip";
		private const string CameraKey = "onboarding.hint.camera";
		private const string SelectionKey = "onboarding.hint.select";
		private const string TimeSpeedKey = "onboarding.hint.speed";

		private readonly FirstRunHints _hints;
		private readonly UIDocument _document;
		private readonly TextService _text;
		private readonly UiRouter _routes;
		private readonly PrototypeCameraController _camera;
		private readonly InteractionHudView _interaction;
		private readonly LiveTimeControls _timeControls;
		private VisualElement _card;
		private Label _label;
		private Button _skip;

		public FirstRunHintsView(FirstRunHints hints, UIDocument document, TextService text, UiRouter routes, PrototypeCameraController camera,
			InteractionHudView interaction, LiveTimeControls timeControls)
		{
			_hints = hints;
			_document = document;
			_text = text;
			_routes = routes;
			_camera = camera;
			_interaction = interaction;
			_timeControls = timeControls;
		}

		public void Start()
		{
			VisualElement root = _document.rootVisualElement;
			_card = root.Q("first-run-hint");
			_label = root.Q<Label>("first-run-hint-text");
			_skip = root.Q<Button>("first-run-hint-skip");
			_skip.clicked += _hints.Skip;
			_camera.UserMoved += OnCameraMoved;
			_timeControls.Changed += OnTimeControlsUsed;
			_hints.Changed += Refresh;
			_routes.Changed += Refresh;
			_text.LanguageChanged += OnLanguageChanged;
			Refresh();
		}

		public void Tick()
		{
			if (!_hints.IsFinished && _interaction.IsMenuOpen)
			{
				_hints.Complete(FirstRunHint.Selection);
			}
		}

		public void Dispose()
		{
			if (_card == null)
			{
				return;
			}

			_skip.clicked -= _hints.Skip;
			_camera.UserMoved -= OnCameraMoved;
			_timeControls.Changed -= OnTimeControlsUsed;
			_hints.Changed -= Refresh;
			_routes.Changed -= Refresh;
			_text.LanguageChanged -= OnLanguageChanged;
			_card = null;
		}

		private void OnCameraMoved()
		{
			_hints.Complete(FirstRunHint.Camera);
		}

		private void OnTimeControlsUsed()
		{
			_hints.Complete(FirstRunHint.TimeSpeed);
		}

		private void OnLanguageChanged(string language)
		{
			Refresh();
		}

		private void Refresh()
		{
			FirstRunHint? current = _hints.Current;
			_card.EnableInClassList(HiddenClass, current == null || _routes.Current != UiRoute.Live);

			if (current == null)
			{
				return;
			}

			_label.text = _text.Get(KeyOf(current.Value));
			_skip.text = _text.Get(SkipKey);
			_skip.tooltip = _skip.text;
		}

		private static string KeyOf(FirstRunHint hint)
		{
			return hint switch
			{
				FirstRunHint.Camera => CameraKey,
				FirstRunHint.Selection => SelectionKey,
				_ => TimeSpeedKey
			};
		}
	}
}
