using System;
using UnityEngine;
using UnityEngine.UIElements;
using RD.DependencyInjection;

namespace LifeSim.Presentation.UI.Common
{
	public sealed class TooltipView : IStartable, IDisposable
	{
		public const string CaptionedClass = "captioned";
		public const string KeyboardFocusClass = "keyboard-focus";
		public const long HoverDelayMilliseconds = 400;

		private const string HiddenClass = "hidden";
		private const long FollowMilliseconds = 100;
		private const float GapPixels = 10f;
		private const float MarginPixels = 12f;

		private readonly UIDocument _document;
		private VisualElement _root;
		private Label _bubble;
		private VisualElement _target;
		private VisualElement _keyboardFocused;
		private IVisualElementScheduledItem _delay;
		private IVisualElementScheduledItem _follow;
		private bool _pointerPressed;

		public TooltipView(UIDocument document)
		{
			_document = document;
		}

		public void Start()
		{
			_root = _document.rootVisualElement;
			_bubble = new Label { name = "tooltip", pickingMode = PickingMode.Ignore };
			_bubble.AddToClassList("ui-tooltip");
			_bubble.AddToClassList(HiddenClass);
			_root.Q("tooltip-layer").Add(_bubble);
			_delay = _root.schedule.Execute(Show);
			_delay.Pause();
			_follow = _root.schedule.Execute(Follow).Every(FollowMilliseconds);
			_follow.Pause();
			_bubble.RegisterCallback<GeometryChangedEvent>(OnBubbleResized);
			_root.RegisterCallback<PointerOverEvent>(OnPointerOver, TrickleDown.TrickleDown);
			_root.RegisterCallback<PointerLeaveEvent>(OnPointerLeave);
			_root.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
			_root.RegisterCallback<PointerUpEvent>(OnPointerUp, TrickleDown.TrickleDown);
			_root.RegisterCallback<FocusInEvent>(OnFocusIn, TrickleDown.TrickleDown);
			_root.RegisterCallback<FocusOutEvent>(OnFocusOut, TrickleDown.TrickleDown);
		}

		public void Dispose()
		{
			if (_root == null)
			{
				return;
			}

			_root.UnregisterCallback<PointerOverEvent>(OnPointerOver, TrickleDown.TrickleDown);
			_root.UnregisterCallback<PointerLeaveEvent>(OnPointerLeave);
			_root.UnregisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
			_root.UnregisterCallback<PointerUpEvent>(OnPointerUp, TrickleDown.TrickleDown);
			_root.UnregisterCallback<FocusInEvent>(OnFocusIn, TrickleDown.TrickleDown);
			_root.UnregisterCallback<FocusOutEvent>(OnFocusOut, TrickleDown.TrickleDown);
			_bubble.UnregisterCallback<GeometryChangedEvent>(OnBubbleResized);
			ClearKeyboardFocus();
			Hide();
			_bubble.RemoveFromHierarchy();
			_root = null;
		}

		private void OnPointerOver(PointerOverEvent evt)
		{
			VisualElement source = FindSource(evt.target as VisualElement);

			if (source == _target)
			{
				return;
			}

			Hide();

			if (source != null)
			{
				_target = source;
				_delay.ExecuteLater(HoverDelayMilliseconds);
			}
		}

		private void OnPointerLeave(PointerLeaveEvent evt)
		{
			Hide();
		}

		private void OnPointerDown(PointerDownEvent evt)
		{
			_pointerPressed = true;
			ClearKeyboardFocus();
			Hide();
		}

		private void OnPointerUp(PointerUpEvent evt)
		{
			_pointerPressed = false;
		}

		private void OnFocusIn(FocusInEvent evt)
		{
			ClearKeyboardFocus();

			if (_pointerPressed || evt.target is not VisualElement focused)
			{
				return;
			}

			_keyboardFocused = focused;
			_keyboardFocused.AddToClassList(KeyboardFocusClass);
			Hide();
			_target = FindSource(focused);
			Show();
		}

		private void OnFocusOut(FocusOutEvent evt)
		{
			ClearKeyboardFocus();
			Hide();
		}

		private void ClearKeyboardFocus()
		{
			_keyboardFocused?.RemoveFromClassList(KeyboardFocusClass);
			_keyboardFocused = null;
		}

		private void Show()
		{
			if (_target == null || !IsShown(_target))
			{
				Hide();

				return;
			}

			_bubble.text = _target.tooltip;
			_bubble.RemoveFromClassList(HiddenClass);
			Place();
			_follow.Resume();
		}

		private void Hide()
		{
			_target = null;
			_delay.Pause();
			_follow.Pause();
			_bubble.AddToClassList(HiddenClass);
		}

		private void Follow()
		{
			if (_target == null || string.IsNullOrEmpty(_target.tooltip) || !IsShown(_target))
			{
				Hide();

				return;
			}

			_bubble.text = _target.tooltip;
			Place();
		}

		private void OnBubbleResized(GeometryChangedEvent evt)
		{
			if (_target != null)
			{
				Place();
			}
		}

		private void Place()
		{
			Vector2 size = _bubble.layout.size;

			if (float.IsNaN(size.x) || float.IsNaN(size.y))
			{
				return;
			}

			Vector2 position = TooltipLayout.Place(_bubble.parent.WorldToLocal(_target.worldBound), size, _bubble.parent.layout.size, GapPixels, MarginPixels);
			_bubble.style.left = position.x;
			_bubble.style.top = position.y;
		}

		private static VisualElement FindSource(VisualElement element)
		{
			for (VisualElement current = element; current != null; current = current.parent)
			{
				if (current.ClassListContains(CaptionedClass))
				{
					return null;
				}

				if (!string.IsNullOrEmpty(current.tooltip))
				{
					return current;
				}
			}

			return null;
		}

		private static bool IsShown(VisualElement element)
		{
			if (element.panel == null)
			{
				return false;
			}

			for (VisualElement current = element; current != null; current = current.parent)
			{
				if (current.resolvedStyle.display == DisplayStyle.None)
				{
					return false;
				}
			}

			return true;
		}
	}
}
