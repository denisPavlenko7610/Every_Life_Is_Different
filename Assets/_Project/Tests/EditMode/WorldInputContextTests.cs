using LifeSim.Presentation.Input;
using NUnit.Framework;
using UnityEngine;

namespace LifeSim.EditModeTests
{
	public sealed class WorldInputContextTests
	{
		[Test]
		public void Sample_UsesOneSnapshotForTheWholeFrame()
		{
			WorldInputContext context = new WorldInputContext();
			context.Sample();
			Vector2 position = context.Position;
			Vector2 delta = context.Delta;
			float scroll = context.Scroll;
			bool leftPressed = context.LeftPressed;
			bool rightHeld = context.RightHeld;
			Vector2 pan = context.Pan;

			context.Sample();

			Assert.That(context.Position, Is.EqualTo(position));
			Assert.That(context.Delta, Is.EqualTo(delta));
			Assert.That(context.Scroll, Is.EqualTo(scroll));
			Assert.That(context.LeftPressed, Is.EqualTo(leftPressed));
			Assert.That(context.RightHeld, Is.EqualTo(rightHeld));
			Assert.That(context.Pan, Is.EqualTo(pan));
		}
	}
}