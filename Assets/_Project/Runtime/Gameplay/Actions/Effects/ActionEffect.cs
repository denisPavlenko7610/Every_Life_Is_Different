using LifeSim.Gameplay.Needs;

namespace LifeSim.Gameplay.Actions.Effects
{
	public readonly struct ActionEffect
	{
		public ActionEffect(ActionEffectKind kind, NeedKind need, decimal amount)
		{
			Kind = kind;
			Need = need;
			Amount = amount;
		}

		public ActionEffectKind Kind { get; }

		public NeedKind Need { get; }

		public decimal Amount { get; }
	}
}
