using System;
using RD.DependencyInjection;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace LifeSim.Presentation.Housing
{
	public sealed class HomeNavigation : IStartable, ITickable, IDisposable
	{
		private readonly NavMeshSurface _surface;
		private NavMeshData _authored;
		private NavMeshData _data;
		private AsyncOperation _update;
		private bool _isStale;
		private bool _awaitsAgents;

		public HomeNavigation(NavMeshSurface surface)
		{
			_surface = surface;
		}

		public bool IsUpdating => _isStale || _update != null;

		public void Start()
		{
			_authored = _surface.navMeshData;
			_data = UnityEngine.Object.Instantiate(_authored);
			_surface.RemoveData();
			_surface.navMeshData = _data;
			_surface.AddData();
		}

		public void Refresh()
		{
			_isStale = true;
		}

		public void Rebuild()
		{
			Physics.SyncTransforms();
			_surface.BuildNavMesh();
			UnityEngine.Object.Destroy(_data);
			_data = _surface.navMeshData;
			_isStale = false;
		}

		public void Tick()
		{
			if (_update != null)
			{
				FollowUpdate();

				return;
			}

			if (!_isStale)
			{
				return;
			}

			_isStale = false;
			_update = _surface.UpdateNavMesh(_data);
		}

		private void FollowUpdate()
		{
			if (!_update.isDone)
			{
				return;
			}

			if (!_awaitsAgents)
			{
				_awaitsAgents = true;

				return;
			}

			_awaitsAgents = false;
			_update = null;
		}

		public void Dispose()
		{
			if (_data == null)
			{
				return;
			}

			if (_surface != null)
			{
				_surface.RemoveData();
				_surface.navMeshData = _authored;
			}

			NavMeshBuilder.Cancel(_data);
			UnityEngine.Object.Destroy(_data);
			_data = null;
		}
	}
}
