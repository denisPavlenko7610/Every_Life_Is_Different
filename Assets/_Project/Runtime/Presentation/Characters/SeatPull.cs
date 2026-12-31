namespace LifeSim.Presentation.Characters
{
	public readonly struct SeatPull
	{
		public readonly float Distance;
		public readonly float Rest;
		public readonly float Clearance;

		public SeatPull(float distance, float rest, float clearance)
		{
			Distance = distance;
			Rest = rest;
			Clearance = clearance;
		}
	}
}
