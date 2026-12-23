using System.Collections.Generic;
using LifeSim.Gameplay.World.Weather;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class WeatherForecastTests
	{
		private const long Start = 480;
		private const long Horizon = Start + 60 * 24 * 60;

		[Test]
		public void FirstSpellIsClear()
		{
			for (long seed = 0; seed < 50; seed++)
			{
				WeatherForecast forecast = new WeatherForecast(seed, Start);

				Assert.That(forecast.At(Start), Is.EqualTo(WeatherKind.Clear));
				Assert.That(forecast.At(Start + WeatherForecast.MinSpellMinutes - 1), Is.EqualTo(WeatherKind.Clear));
			}
		}

		[Test]
		public void SameSeedGivesTheSameWeatherInAnyQueryOrder()
		{
			WeatherForecast forward = new WeatherForecast(7, Start);
			WeatherForecast jumping = new WeatherForecast(7, Start);
			WeatherKind late = jumping.At(Horizon);

			for (long tick = Start; tick <= Horizon; tick += 30)
			{
				Assert.That(jumping.At(tick), Is.EqualTo(forward.At(tick)));
			}

			Assert.That(jumping.At(Horizon), Is.EqualTo(late));
		}

		[Test]
		public void EveryKindAppearsAndClearPrevails()
		{
			WeatherForecast forecast = new WeatherForecast(3, Start);
			Dictionary<WeatherKind, int> minutes = new Dictionary<WeatherKind, int>();

			for (long tick = Start; tick < Horizon; tick++)
			{
				WeatherKind kind = forecast.At(tick);
				minutes[kind] = minutes.TryGetValue(kind, out int count) ? count + 1 : 1;
			}

			Assert.That(minutes.Count, Is.EqualTo(4));
			Assert.That(minutes[WeatherKind.Clear], Is.GreaterThan(minutes[WeatherKind.Rain]));
		}

		[Test]
		public void DifferentSeedsDiffer()
		{
			WeatherForecast first = new WeatherForecast(1, Start);
			WeatherForecast second = new WeatherForecast(2, Start);
			int different = 0;

			for (long tick = Start; tick < Horizon; tick += 60)
			{
				different += first.At(tick) == second.At(tick) ? 0 : 1;
			}

			Assert.That(different, Is.GreaterThan(0));
		}
	}
}
