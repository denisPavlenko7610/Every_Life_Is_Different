using System;
using System.Collections.Generic;
using System.IO;
using LifeSim.Infrastructure.Content;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace LifeSim.Editor.World
{
	public sealed class CityLayoutWindow : EditorWindow
	{
		private const string TemplatePath = "Assets/_Project/Editor/World/CityLayoutWindow.uxml";
		private ObjectField _blueprint;
		private Label _status;
		private VisualElement _map;
		private Button _export;
		private CityLayoutData _layout;

		[MenuItem("LifeSim/World/City Layout")]
		public static void ShowWindow()
		{
			CityLayoutWindow window = GetWindow<CityLayoutWindow>();
			window.titleContent = new GUIContent("City Layout");
			window.minSize = new Vector2(540, 530);
		}

		public void CreateGUI()
		{
			AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(TemplatePath).CloneTree(rootVisualElement);
			_blueprint = rootVisualElement.Q<ObjectField>("blueprint");
			_status = rootVisualElement.Q<Label>("status");
			_map = rootVisualElement.Q("map");
			_export = rootVisualElement.Q<Button>("export");
			_blueprint.objectType = typeof(TextAsset);
			_blueprint.allowSceneObjects = false;
			_blueprint.SetValueWithoutNotify(AssetDatabase.LoadAssetAtPath<TextAsset>(CityLayoutAuthoring.WillowbrookPath));
			_blueprint.RegisterValueChangedCallback(_ => ValidateBlueprint());
			rootVisualElement.Q<Button>("validate").clicked += ValidateBlueprint;
			_export.clicked += ExportBlueprint;
			_map.RegisterCallback<GeometryChangedEvent>(_ => DrawMap());
			ValidateBlueprint();
		}

		private void ValidateBlueprint()
		{
			_layout = null;
			_export.SetEnabled(false);

			try
			{
				_layout = CityLayoutAuthoring.Read((TextAsset)_blueprint.value);
				IReadOnlyList<string> errors = CityLayoutAuthoring.Validate(_layout);
				_status.text = errors.Count == 0
					? _layout.cityId + " • v" + _layout.layoutVersion + " • " + _layout.lots.Length + " lots validated"
					: string.Join(Environment.NewLine, errors);
				_export.SetEnabled(errors.Count == 0);
			}
			catch (Exception error) when (error is ArgumentException || error is IOException)
			{
				_status.text = error.Message;
			}

			DrawMap();
		}

		private void ExportBlueprint()
		{
			try
			{
				CityLayoutAsset asset = CityLayoutAuthoring.Export((TextAsset)_blueprint.value);
				_status.text = "Exported " + AssetDatabase.GetAssetPath(asset);
				EditorGUIUtility.PingObject(asset);
			}
			catch (Exception error) when (error is ArgumentException || error is InvalidOperationException || error is IOException)
			{
				_status.text = error.Message;
			}
		}

		private void DrawMap()
		{
			_map.Clear();

			if (_layout == null || !_layout.bounds.ToBounds().HasArea)
			{
				return;
			}

			LayoutRectangle city = _layout.bounds;
			float width = city.maxX - city.minX;
			float height = city.maxZ - city.minZ;
			float scale = Mathf.Min(_map.layout.width / width, _map.layout.height / height);

			if (float.IsNaN(scale) || scale <= 0f)
			{
				return;
			}

			Vector2 origin = new Vector2((_map.layout.width - width * scale) / 2, (_map.layout.height - height * scale) / 2);
			AddRegion(city, city, origin, scale, "layout-ground");

			foreach (LayoutRectangle road in _layout.roads ?? Array.Empty<LayoutRectangle>())
			{
				AddRegion(road, city, origin, scale, "layout-road");
			}

			foreach (LayoutLot lot in _layout.lots ?? Array.Empty<LayoutLot>())
			{
				if (lot == null)
				{
					continue;
				}

				bool house = string.IsNullOrEmpty(lot.placeId);
				AddRegion(lot.bounds, city, origin, scale, house ? "layout-house" : "layout-public", lot.id == lot.kind ? lot.id : lot.id + " • " + lot.kind);

				foreach (LayoutEntrance entrance in lot.entrances ?? Array.Empty<LayoutEntrance>())
				{
					if (entrance != null)
					{
						AddRegion(entrance.Corridor(lot.bounds), city, origin, scale, "layout-entrance");
					}
				}
			}
		}

		private void AddRegion(LayoutRectangle area, LayoutRectangle city, Vector2 origin, float scale, string styleClass, string text = null)
		{
			if (!area.ToBounds().HasArea)
			{
				return;
			}

			VisualElement region = new VisualElement { pickingMode = PickingMode.Ignore };
			region.AddToClassList("layout-region");
			region.AddToClassList(styleClass);
			region.style.left = origin.x + (area.minX - city.minX) * scale;
			region.style.top = origin.y + (city.maxZ - area.maxZ) * scale;
			region.style.width = (area.maxX - area.minX) * scale;
			region.style.height = (area.maxZ - area.minZ) * scale;

			if (text != null)
			{
				region.Add(new Label(text) { pickingMode = PickingMode.Ignore });
			}

			_map.Add(region);
		}
	}
}

