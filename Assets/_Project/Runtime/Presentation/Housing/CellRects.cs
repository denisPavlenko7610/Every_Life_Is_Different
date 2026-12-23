using System;
using System.Collections.Generic;
using UnityEngine;

namespace LifeSim.Presentation.Housing
{
	public static class CellRects
	{
		public const int Skipped = 0;

		public static List<RectInt> Of(int width, int depth, Func<int, int, int> groupOf)
		{
			int[] groups = new int[width * depth];

			for (int z = 0; z < depth; z++)
			{
				for (int x = 0; x < width; x++)
				{
					groups[z * width + x] = groupOf(x, z);
				}
			}

			List<RectInt> rects = new List<RectInt>();

			for (int z = 0; z < depth; z++)
			{
				for (int x = 0; x < width; x++)
				{
					int group = groups[z * width + x];

					if (group == Skipped)
					{
						continue;
					}

					int right = x + 1;

					while (right < width && groups[z * width + right] == group)
					{
						right++;
					}

					int top = z + 1;

					while (top < depth && IsWhole(groups, width, x, right, top, group))
					{
						top++;
					}

					for (int row = z; row < top; row++)
					{
						Array.Fill(groups, Skipped, row * width + x, right - x);
					}

					rects.Add(new RectInt(x, z, right - x, top - z));
				}
			}

			return rects;
		}

		private static bool IsWhole(int[] groups, int width, int from, int to, int row, int group)
		{
			for (int x = from; x < to; x++)
			{
				if (groups[row * width + x] != group)
				{
					return false;
				}
			}

			return true;
		}
	}
}
