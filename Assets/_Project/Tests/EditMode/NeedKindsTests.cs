using System;
using LifeSim.Gameplay.Needs;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class NeedKindsTests
	{
		[Test]
		public void ParameterNameMapsEveryNeedAndRejectsUnknownValues()
		{
			Assert.That(NeedKinds.ParameterName(NeedKind.Hunger), Is.EqualTo("hunger"));
			Assert.That(NeedKinds.ParameterName(NeedKind.Energy), Is.EqualTo("energy"));
			Assert.That(NeedKinds.ParameterName(NeedKind.Hygiene), Is.EqualTo("hygiene"));
			Assert.That(NeedKinds.ParameterName(NeedKind.Social), Is.EqualTo("social"));
			Assert.That(NeedKinds.ParameterName(NeedKind.Fun), Is.EqualTo("fun"));
			Assert.Throws<ArgumentOutOfRangeException>(() => NeedKinds.ParameterName((NeedKind)int.MaxValue));
		}
	}
}