using System;
using UnityEngine.InputSystem;

namespace LifeSim.PlayModeTests
{
	public sealed class GameViewInputScope : IDisposable
	{
		private readonly InputSettings _settings;
		private readonly InputSettings.EditorInputBehaviorInPlayMode _previousBehavior;
		private readonly InputSettings.BackgroundBehavior _previousBackground;

		public GameViewInputScope()
		{
			_settings = InputSystem.settings;
			_previousBehavior = _settings.editorInputBehaviorInPlayMode;
			_previousBackground = _settings.backgroundBehavior;
			_settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
			_settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
		}

		public void Dispose()
		{
			_settings.editorInputBehaviorInPlayMode = _previousBehavior;
			_settings.backgroundBehavior = _previousBackground;
		}
	}
}
