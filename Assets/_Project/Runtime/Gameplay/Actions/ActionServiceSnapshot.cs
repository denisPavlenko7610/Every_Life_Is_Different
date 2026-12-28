using System;
using LifeSim.Gameplay.Actions.Effects;

namespace LifeSim.Gameplay.Actions
{
	[Serializable]
	public sealed class ActionServiceSnapshot
	{
		public int Sequence;
		public ActionEffectLedgerSnapshot EffectLedger;
		public ActiveActionSnapshot[] ActiveActions;
	}
}
