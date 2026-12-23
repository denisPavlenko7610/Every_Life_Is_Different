using System;

namespace LifeSim.Gameplay.World.Weather
{
	public sealed class WeatherForecast
	{
		public const int MinSpellMinutes = 180;
		public const int MaxSpellMinutes = 540;
		public const int ClearWeight = 60;
		public const int RainWeight = 20;
		public const int StormWeight = 8;
		public const int FogWeight = 12;

		private const int TotalWeight = ClearWeight + RainWeight + StormWeight + FogWeight;
		private const ulong SeedSalt = 0x5745415448455231UL;
		private const ulong Increment = 0x9E3779B97F4A7C15UL;

		private readonly ulong _seed;
		private readonly long _startTick;
		private long _index;
		private long _spellStart;
		private long _spellEnd;
		private WeatherKind _kind;

		public WeatherForecast(long seed, long startTick)
		{
			if (startTick < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(startTick), "Start tick must not be negative.");
			}

			_seed = unchecked((ulong)seed) ^ SeedSalt;
			_startTick = startTick;
			Rewind();
		}

		public WeatherKind At(long tick)
		{
			if (tick < _spellStart)
			{
				Rewind();
			}

			while (tick >= _spellEnd)
			{
				_index++;
				_spellStart = _spellEnd;
				_spellEnd += LengthOf(_index);
				_kind = KindOf(_index);
			}

			return _kind;
		}

		private void Rewind()
		{
			_index = 0;
			_spellStart = _startTick;
			_spellEnd = _startTick + LengthOf(0);
			_kind = WeatherKind.Clear;
		}

		private int LengthOf(long index)
		{
			return MinSpellMinutes + (int)(Draw(index * 2) % (MaxSpellMinutes - MinSpellMinutes + 1));
		}

		private WeatherKind KindOf(long index)
		{
			int roll = (int)(Draw(index * 2 + 1) % TotalWeight);

			if (roll < ClearWeight)
			{
				return WeatherKind.Clear;
			}

			if (roll < ClearWeight + RainWeight)
			{
				return WeatherKind.Rain;
			}

			return roll < ClearWeight + RainWeight + StormWeight ? WeatherKind.Storm : WeatherKind.Fog;
		}

		private ulong Draw(long index)
		{
			unchecked
			{
				ulong value = _seed + (ulong)(index + 1) * Increment;
				value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL;
				value = (value ^ (value >> 27)) * 0x94D049BB133111EBUL;

				return value ^ (value >> 31);
			}
		}
	}
}
