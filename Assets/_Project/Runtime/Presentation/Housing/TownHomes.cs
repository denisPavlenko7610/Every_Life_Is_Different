using System;
using System.Collections.Generic;

namespace LifeSim.Presentation.Housing
{
	public sealed class TownHomes
	{
		public TownHomes(IReadOnlyList<HomeBuilding> all)
		{
			All = all ?? throw new ArgumentNullException(nameof(all));
		}

		public IReadOnlyList<HomeBuilding> All { get; }
	}
}
