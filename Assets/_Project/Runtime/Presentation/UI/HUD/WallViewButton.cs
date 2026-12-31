using System;
using LifeSim.Application.Text;
using LifeSim.Presentation.Housing;
using RD.DependencyInjection;
using UnityEngine.UIElements;

namespace LifeSim.Presentation.UI.HUD
{
	public sealed class WallViewButton : IStartable, ITickable, IDisposable
	{
		private const string Hidden = "hidden";
		private const string HomeViewClass = "home-view";
		private const string VisitViewClass = "home-visit";
		private const string WholeKey = "hud.walls_whole";
		private const string CutKey = "hud.walls_cut";
		private const string DownKey = "hud.walls_down";
		private const string ClassPrefix = "camera-toolbar__button--walls-";

		private readonly UIDocument _document;
		private readonly TextService _text;
		private readonly HomeViewController _home;
		private Button _button;

		public WallViewButton(UIDocument document, TextService text, HomeViewController home)
		{
			_document = document;
			_text = text;
			_home = home;
		}

		public void Start()
		{
			_button = _document.rootVisualElement.Q<Button>("camera-walls");
			_button.clicked += _home.CycleView;
			_home.Changed += Refresh;
			_text.LanguageChanged += OnLanguageChanged;
			Refresh();
		}

		public void Tick()
		{
			_button?.EnableInClassList(Hidden, !_home.ShowsInterior);
			_document.rootVisualElement?.EnableInClassList(HomeViewClass, _home.ShowsInterior);
			_document.rootVisualElement?.EnableInClassList(VisitViewClass, _home.ShowsInterior && !_home.ShowsOwnInterior);
		}

		public void Dispose()
		{
			_home.Changed -= Refresh;
			_text.LanguageChanged -= OnLanguageChanged;

			if (_button != null)
			{
				_button.clicked -= _home.CycleView;
			}

			_button = null;
		}

		private void OnLanguageChanged(string language)
		{
			Refresh();
		}

		private void Refresh()
		{
			_button.tooltip = _text.Get(KeyOf(_home.View));

			foreach (WallView view in Enum.GetValues(typeof(WallView)))
			{
				_button.EnableInClassList(ClassPrefix + view.ToString().ToLowerInvariant(), view == _home.View);
			}
		}

		private static string KeyOf(WallView view)
		{
			switch (view)
			{
				case WallView.Cut:
					return CutKey;
				case WallView.Down:
					return DownKey;
				default:
					return WholeKey;
			}
		}
	}
}
