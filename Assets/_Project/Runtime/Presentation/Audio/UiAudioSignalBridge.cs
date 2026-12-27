using System;
using RD.Audio;
using RD.DependencyInjection;
using UnityEngine.UIElements;

namespace LifeSim.Presentation.Audio
{
	public sealed class UiAudioSignalBridge : IStartable, IDisposable
	{
		public const string ClickCueKey = "ui.click";

		private readonly AudioService _audio;
		private readonly UIDocument _document;
		private readonly AudioCue _clickCue;
		private VisualElement _root;
		private bool _started;

		public UiAudioSignalBridge(AudioService audio, AudioCueCatalog catalog, UIDocument document)
		{
			_audio = audio ?? throw new ArgumentNullException(nameof(audio));
			_document = document ?? throw new ArgumentNullException(nameof(document));

			if (catalog == null)
			{
				throw new ArgumentNullException(nameof(catalog));
			}

			AudioClipDefinition clickDefinition = null;

			foreach (AudioClipDefinition definition in catalog.Definitions)
			{
				if (definition.Key == ClickCueKey)
				{
					clickDefinition = definition;

					break;
				}
			}

			if (clickDefinition == null || clickDefinition.Bus != AudioBus.Ui || clickDefinition.Signal != AudioCueSignal.None)
			{
				throw new InvalidOperationException("The audio catalog requires a 2D UI click cue.");
			}

			_clickCue = clickDefinition.Cue;
		}

		public void Start()
		{
			if (_started)
			{
				return;
			}

			_root = _document.rootVisualElement;

			if (_root == null)
			{
				throw new InvalidOperationException("The UI document has no root visual element.");
			}

			_root.RegisterCallback<ClickEvent>(OnClick);
			_started = true;
		}

		public void Dispose()
		{
			if (!_started)
			{
				return;
			}

			_root.UnregisterCallback<ClickEvent>(OnClick);
			_root = null;
			_started = false;
		}

		private void OnClick(ClickEvent clickEvent)
		{
			_audio.TryPlay(_clickCue, out _);
		}
	}
}