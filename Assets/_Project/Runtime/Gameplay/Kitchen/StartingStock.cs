using System.Collections.Generic;

namespace LifeSim.Gameplay.Kitchen
{
	public static class StartingStock
	{
		public static IReadOnlyList<KeyValuePair<string, int>> Standard { get; } = new List<KeyValuePair<string, int>>
		{
			new KeyValuePair<string, int>("bread", 1),
			new KeyValuePair<string, int>("cheese", 1),
			new KeyValuePair<string, int>("apple", 2),
			new KeyValuePair<string, int>("water", 2)
		}.AsReadOnly();
	}
}
