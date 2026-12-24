using System;
using UnityEngine;

namespace LifeSim.Editor.Survival
{
	internal sealed class HullLoft
	{
		private readonly float[] _stations;
		private readonly float[] _halfWidths;
		private readonly float[] _bottoms;
		private readonly float[] _tops;
		private readonly float[] _exponents;
		private readonly float _offsetX;

		public HullLoft(float[] stations, float[] halfWidths, float[] bottoms, float[] tops, float[] exponents, float offsetX = 0f)
		{
			_stations = stations;
			_halfWidths = halfWidths;
			_bottoms = bottoms;
			_tops = tops;
			_exponents = exponents;
			_offsetX = offsetX;
		}

		public Vector3 Center(float z)
		{
			return new Vector3(_offsetX, (Evaluate(_bottoms, z) + Evaluate(_tops, z)) * 0.5f, z);
		}

		public Vector3 Point(float z, float degrees)
		{
			float angle = degrees * Mathf.Deg2Rad;
			float power = 2f / Evaluate(_exponents, z);
			float sine = Mathf.Sin(angle);
			float cosine = Mathf.Cos(angle);
			float halfHeight = (Evaluate(_tops, z) - Evaluate(_bottoms, z)) * 0.5f;

			return Center(z) + new Vector3(
				Mathf.Sign(sine) * Mathf.Pow(Mathf.Abs(sine), power) * Evaluate(_halfWidths, z),
				Mathf.Sign(cosine) * Mathf.Pow(Mathf.Abs(cosine), power) * halfHeight,
				0f);
		}

		public float HalfWidthAt(float z, float y)
		{
			float exponent = Evaluate(_exponents, z);
			float share = Mathf.Clamp01(Mathf.Abs(ShareAt(z, y)));

			return Evaluate(_halfWidths, z) * Mathf.Pow(1f - Mathf.Pow(share, exponent), 1f / exponent);
		}

		public float AngleAt(float z, float y)
		{
			float share = Mathf.Clamp(ShareAt(z, y), -1f, 1f);
			float cosine = Mathf.Sign(share) * Mathf.Pow(Mathf.Abs(share), Evaluate(_exponents, z) * 0.5f);

			return Mathf.Acos(cosine) * Mathf.Rad2Deg;
		}

		public float TopAt(float z)
		{
			return Evaluate(_tops, z);
		}

		private float ShareAt(float z, float y)
		{
			return (y - Center(z).y) / ((Evaluate(_tops, z) - Evaluate(_bottoms, z)) * 0.5f);
		}

		private float Evaluate(float[] values, float z)
		{
			int last = _stations.Length - 1;

			if (z <= _stations[0])
			{
				return values[0];
			}

			if (z >= _stations[last])
			{
				return values[last];
			}

			int index = Array.FindLastIndex(_stations, station => station <= z);
			float step = _stations[index + 1] - _stations[index];
			float share = (z - _stations[index]) / step;
			float square = share * share;
			float cube = square * share;

			return (2f * cube - 3f * square + 1f) * values[index] + (cube - 2f * square + share) * step * SlopeAt(values, index)
				+ (3f * square - 2f * cube) * values[index + 1] + (cube - square) * step * SlopeAt(values, index + 1);
		}

		private float SlopeAt(float[] values, int index)
		{
			if (index == 0 || index == _stations.Length - 1)
			{
				int from = index == 0 ? 0 : index - 1;

				return (values[from + 1] - values[from]) / (_stations[from + 1] - _stations[from]);
			}

			float before = (values[index] - values[index - 1]) / (_stations[index] - _stations[index - 1]);
			float after = (values[index + 1] - values[index]) / (_stations[index + 1] - _stations[index]);

			return before * after <= 0f ? 0f : 2f * before * after / (before + after);
		}
	}
}
