using UnityEngine;
using UnityEngine.InputSystem;

namespace LifeSim.Presentation.Input
{
	public sealed class WorldInputContext
	{
		private int _frame = -1;

		public bool HasPointer { get; private set; }
		public Vector2 Position { get; private set; }
		public Vector2 Delta { get; private set; }
		public float Scroll { get; private set; }
		public bool LeftPressed { get; private set; }
		public bool LeftReleased { get; private set; }
		public bool LeftHeld { get; private set; }
		public bool RightPressed { get; private set; }
		public bool RightHeld { get; private set; }
		public bool Cancel { get; private set; }
		public bool PausePressed { get; private set; }
		public bool Speed1Pressed { get; private set; }
		public bool Speed3Pressed { get; private set; }
		public bool Speed10Pressed { get; private set; }
		public bool Home { get; private set; }
		public bool Map { get; private set; }
		public bool NextMemberPressed { get; private set; }
		public bool Walls { get; private set; }
		public bool Build { get; private set; }
		public bool Repeat { get; private set; }
		public bool Undo { get; private set; }
		public bool Redo { get; private set; }
		public int Turn { get; private set; }
		public bool MiddlePressed { get; private set; }
		public bool MiddleHeld { get; private set; }
		public Vector2 Pan { get; private set; }
		public string PauseKeyDisplayName
		{
			get
			{
				Keyboard keyboard = Keyboard.current;

				return keyboard != null ? keyboard.spaceKey.displayName : string.Empty;
			}
		}

		public string Speed1KeyDisplayName
		{
			get
			{
				Keyboard keyboard = Keyboard.current;

				return keyboard != null ? keyboard.digit1Key.displayName : string.Empty;
			}
		}

		public string Speed3KeyDisplayName
		{
			get
			{
				Keyboard keyboard = Keyboard.current;

				return keyboard != null ? keyboard.digit2Key.displayName : string.Empty;
			}
		}

		public string Speed10KeyDisplayName
		{
			get
			{
				Keyboard keyboard = Keyboard.current;

				return keyboard != null ? keyboard.digit3Key.displayName : string.Empty;
			}
		}

		public string NextMemberKeyDisplayName
		{
			get
			{
				Keyboard keyboard = Keyboard.current;

				return keyboard != null ? keyboard.nKey.displayName : string.Empty;
			}
		}

		public void Sample()
		{
			if (_frame == Time.frameCount)
			{
				return;
			}

			_frame = Time.frameCount;
			Mouse mouse = Mouse.current;
			Keyboard keyboard = Keyboard.current;
			HasPointer = mouse != null;
			Position = HasPointer ? mouse.position.ReadValue() : Vector2.zero;
			Delta = HasPointer ? mouse.delta.ReadValue() : Vector2.zero;
			Scroll = HasPointer ? mouse.scroll.ReadValue().y : 0f;
			LeftPressed = HasPointer && mouse.leftButton.wasPressedThisFrame;
			LeftReleased = HasPointer && mouse.leftButton.wasReleasedThisFrame;
			LeftHeld = HasPointer && mouse.leftButton.isPressed;
			RightPressed = HasPointer && mouse.rightButton.wasPressedThisFrame;
			RightHeld = HasPointer && mouse.rightButton.isPressed;
			Cancel = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
			PausePressed = keyboard != null && keyboard.spaceKey.wasPressedThisFrame;
			Speed1Pressed = keyboard != null && keyboard.digit1Key.wasPressedThisFrame;
			Speed3Pressed = keyboard != null && keyboard.digit2Key.wasPressedThisFrame;
			Speed10Pressed = keyboard != null && keyboard.digit3Key.wasPressedThisFrame;
			Home = keyboard != null && keyboard.homeKey.wasPressedThisFrame;
			Map = keyboard != null && keyboard.mKey.wasPressedThisFrame;
			NextMemberPressed = keyboard != null && keyboard.nKey.wasPressedThisFrame;
			bool control = keyboard != null && keyboard.ctrlKey.isPressed;
			Build = keyboard != null && !control && keyboard.bKey.wasPressedThisFrame;
			Repeat = keyboard != null && keyboard.shiftKey.isPressed;
			Undo = control && keyboard.zKey.wasPressedThisFrame && !keyboard.shiftKey.isPressed;
			Redo = control && (keyboard.yKey.wasPressedThisFrame || keyboard.zKey.wasPressedThisFrame && keyboard.shiftKey.isPressed);
			Turn = keyboard == null || control ? 0 : (keyboard.eKey.wasPressedThisFrame ? 1 : 0) - (keyboard.qKey.wasPressedThisFrame ? 1 : 0);
			Walls = keyboard != null && keyboard.vKey.wasPressedThisFrame;
			MiddlePressed = HasPointer && mouse.middleButton.wasPressedThisFrame;
			MiddleHeld = HasPointer && mouse.middleButton.isPressed;
			Pan = keyboard == null ? Vector2.zero : new Vector2(
				(keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f),
				(keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1f : 0f));
		}
	}
}
