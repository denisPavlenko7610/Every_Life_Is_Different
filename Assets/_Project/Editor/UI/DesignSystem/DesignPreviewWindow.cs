using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace LifeSim.Editor.UI
{
	public sealed class DesignPreviewWindow : EditorWindow
	{
		private const string TemplatePath = "Assets/_Project/Editor/UI/DesignSystem/DesignPreview.uxml";

		[MenuItem("LifeSim/UI/Design System")]
		public static void ShowWindow()
		{
			DesignPreviewWindow window = GetWindow<DesignPreviewWindow>();
			window.titleContent = new GUIContent("LifeSim UI");
			window.minSize = new Vector2(620, 560);
		}

		public void CreateGUI()
		{
			AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(TemplatePath).CloneTree(rootVisualElement);
			rootVisualElement.Q<Button>("preview-disabled").SetEnabled(false);
			rootVisualElement.Q<Button>("preview-primary").schedule.Execute(() => rootVisualElement.Q<Button>("preview-primary").Focus());
		}
	}
}
