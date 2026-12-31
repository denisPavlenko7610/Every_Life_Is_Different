using System;
using LifeSim.Application.Session;
using LifeSim.Gameplay.Housing;
using RD.DependencyInjection;

namespace LifeSim.Presentation.Housing
{
	public sealed class HomeConstruction : IStartable, IDisposable
	{
		private readonly HomeBuildService _homes;
		private readonly HomeBuilding _building;
		private readonly TownHomes _town;
		private readonly HomeSite _site;
		private readonly HomeNavigation _navigation;
		private readonly HomeFurnishings _furnishings;
		private readonly string _homeId;
		private HomeSurroundings _surroundings;

		public HomeConstruction(GameSession session, HomeBuilding building, TownHomes town, HomeSite site, HomeNavigation navigation,
			HomeFurnishings furnishings, [InjectKey("homeId")] string homeId)
		{
			_homes = session.Homes;
			_building = building;
			_town = town;
			_site = site;
			_navigation = navigation;
			_furnishings = furnishings;
			_homeId = homeId;
		}

		public event Action Changed;

		public HomeFurnishings Furnishings => _furnishings;

		public HomePlan Plan => _homes.PlanOf(_homeId);

		public bool CanUndo => _homes.CanUndo(_homeId);

		public bool CanRedo => _homes.CanRedo(_homeId);

		public void Start()
		{
			_homes.Changed += OnChanged;
			ShowPlan();
			HomePlan plan = Plan;

			if (!plan.HasSameContent(_building.CreateInitialPlan()))
			{
				_site.ClearPlants(plan, _furnishings.Goods);
				_navigation.Rebuild();
			}
			else if (HasChangedNeighbour())
			{
				_navigation.Refresh();
			}
		}

		public void Dispose()
		{
			_homes.Changed -= OnChanged;
		}

		public void Survey()
		{
			_surroundings = _site.Read(_furnishings.FindInUse());
		}

		public HomeQuote Check(HomeEdit edit)
		{
			return _homes.Check(_homeId, edit, Surroundings());
		}

		public HomeQuote Apply(HomeEdit edit)
		{
			return _homes.Apply(_homeId, edit, Surroundings());
		}

		public HomeQuote Undo()
		{
			return _homes.Undo(_homeId, Surroundings());
		}

		public HomeQuote Redo()
		{
			return _homes.Redo(_homeId, Surroundings());
		}

		private HomeSurroundings Surroundings()
		{
			return _surroundings ??= _site.Read(_furnishings.FindInUse());
		}

		private bool HasChangedNeighbour()
		{
			foreach (HomeBuilding home in _town.All)
			{
				if (home != _building && _homes.Contains(home.HomeId) && !_homes.PlanOf(home.HomeId).HasSameContent(home.CreateInitialPlan()))
				{
					return true;
				}
			}

			return false;
		}

		private void OnChanged(string homeId)
		{
			if (homeId == _homeId)
			{
				ShowPlan();
				Changed?.Invoke();
			}
		}

		private void ShowPlan()
		{
			HomePlan plan = _homes.PlanOf(_homeId);

			bool isRebuilt = _building.Show(plan);
			bool isRefurnished = _furnishings.Show(plan);

			if (isRebuilt || isRefurnished)
			{
				_site.ClearPlants(plan, _furnishings.Goods);
				_navigation.Refresh();
				_surroundings = null;
			}
		}
	}
}
