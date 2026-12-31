namespace LifeSim.Presentation.Lighting
{
	public readonly struct ShadowFit
	{
		public ShadowFit(float distance, float split0, float split1, float split2)
		{
			Distance = distance;
			Split0 = split0;
			Split1 = split1;
			Split2 = split2;
		}

		public float Distance { get; }

		public float Split0 { get; }

		public float Split1 { get; }

		public float Split2 { get; }
	}
}
