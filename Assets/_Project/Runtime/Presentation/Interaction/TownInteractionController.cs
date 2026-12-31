using System;
using LifeSim.Application.Actions;
using LifeSim.Application.Session;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Simulation;
using LifeSim.Presentation.Cameras;
using LifeSim.Presentation.Characters;
using LifeSim.Presentation.Housing;
using LifeSim.Presentation.Input;
using LifeSim.Presentation.UI.Interaction;
using LifeSim.Presentation.Vfx;
using LifeSim.Gameplay.World;
using RD.DependencyInjection;
using UnityEngine;

namespace LifeSim.Presentation.Interaction
{
	public sealed class TownInteractionController : IWorldCommands, IStartable, ITickable, IDisposable
	{
		private readonly GameSession _session;
		private readonly PlayerActionQueue _playerActions;
		private readonly InteractionHudView _hud;
		private readonly ActionVfxPresenter _vfx;
		private readonly WorldPointerInput _pointer;
		private readonly PrototypeCameraController _rig;
		private readonly HomeViewController _home;
		private CharacterView _actor;

		public TownInteractionController(GameSession session, PlayerActionQueue playerActions, InteractionHudView hud, ActionVfxPresenter vfx,
			WorldPointerInput pointer, PrototypeCameraController rig, HomeViewController home)
		{
			_session = session;
			_playerActions = playerActions;
			_hud = hud;
			_vfx = vfx;
			_pointer = pointer;
			_rig = rig;
			_home = home;
		}

		private bool IsControlled => _actor != null && !_session.IsDisposed && _session.ControlledActorId == _actor.ActorId;

		public void Start()
		{
			_pointer.Bind(_rig.ViewCamera, this, _hud, _home.IsSeeThrough);
			_hud.ActionChosen += OnActionChosen;
			_hud.CommandChosen += OnCommandChosen;
			_hud.MenuClosed += OnMenuClosed;
			_vfx.Refresh();
		}

		public void Tick()
		{
			if (IsControlled && _actor.IsStrolling)
			{
				Vector3 position = _actor.transform.position;
				_playerActions.ReportStroll(_actor.ActorId, new WorldPosition(position.x, position.y, position.z));
			}
		}

		public void Dispose()
		{
			_hud.ActionChosen -= OnActionChosen;
			_hud.CommandChosen -= OnCommandChosen;
			_hud.MenuClosed -= OnMenuClosed;
			_actor = null;
		}

		public void BindActor(CharacterView actor)
		{
			_actor = actor;
		}

		public ActionAvailability AvailabilityOf(InteractionPoint point, ActionDefinitionAsset action)
		{
			return InteractionRequests.Availability(_session, _actor.ActorId, _actor.Mover, point, action);
		}

		public void OpenMenu(InteractionPoint point, Vector2 screenPosition)
		{
			if (!IsControlled || IsInForeignHome(point))
			{
				return;
			}

			_hud.ShowMenu(point, screenPosition, AvailabilityOf);

			if (_hud.IsMenuOpen)
			{
				_vfx.ShowHighlight(point);
			}
		}

		public bool OpenPersonMenu(CharacterView person, Vector2 screenPosition)
		{
			if (!IsControlled || person.Character == null || person.ActorId == _actor.ActorId)
			{
				return false;
			}

			_hud.ShowPersonMenu(person, screenPosition);

			return true;
		}

		private bool IsInForeignHome(InteractionPoint point)
		{
			return _session.Objects.TryGet(point.TargetId, out WorldObject target)
				&& target.IsForeignTo(_session.Characters.Get(_actor.ActorId).State.HomeId);
		}

		public void RequestMove(Vector3 destination)
		{
			if (!IsControlled)
			{
				return;
			}

			_session.Queue.CancelCurrent(_actor.ActorId);

			if (!_actor.StrollTo(destination))
			{
				_hud.ShowFailure(ActionFailure.Unreachable);
			}
		}

		private void OnActionChosen(InteractionPoint point, ActionDefinitionAsset action)
		{
			if (IsControlled)
			{
				OnCommandChosen(InteractionRequests.Command(_actor.ActorId, point, action));
			}
		}

		private void OnCommandChosen(ActionCommand command)
		{
			if (!IsControlled)
			{
				return;
			}

			EnqueueResult result = _playerActions.Enqueue(command);

			if (!result.Accepted)
			{
				_hud.ShowFailure(result.Failure);
			}
		}

		private void OnMenuClosed()
		{
			_vfx.ClearHighlight();
		}
	}
}
