using System.Collections.Generic;
using LifeSim.Gameplay.Content;
using UnityEngine;

namespace LifeSim.Presentation.Interaction
{
	[DisallowMultipleComponent]
	public sealed class InteractionPoint : MonoBehaviour
	{
		[SerializeField] private string _targetId;
		[SerializeField] private string _definitionId;
		[SerializeField] private string _slotId;
		[SerializeField] private Transform _approachPoint;
		[SerializeField] private Transform _performAnchor;
		[SerializeField] private ActionDefinitionAsset[] _actions;
		[SerializeField] private InteractionPoint[] _additionalReservations;

		public string TargetId => _targetId;

		public string DefinitionId => _definitionId;

		public string SlotId => _slotId;

		public string LabelKey => ContentTextKeys.Name("item", _definitionId);

		public ActionDefinitionAsset[] Actions => _actions;

		public InteractionPoint[] AdditionalReservations => _additionalReservations;

		public Vector3 ApproachPosition => _approachPoint.position;

		public Quaternion ApproachRotation => _approachPoint.rotation;

		public Vector3 AnchorPosition => _performAnchor.position;

		public Quaternion AnchorRotation => _performAnchor.rotation;

		public void Configure(string targetId, string definitionId, string slotId, Transform approachPoint, Transform performAnchor,
			ActionDefinitionAsset[] actions, params InteractionPoint[] additionalReservations)
		{
			_targetId = targetId;
			_definitionId = definitionId;
			_slotId = slotId;
			_approachPoint = approachPoint;
			_performAnchor = performAnchor;
			_actions = actions;
			_additionalReservations = additionalReservations;
		}

		private void OnValidate()
		{
			if (string.IsNullOrWhiteSpace(_targetId) || string.IsNullOrWhiteSpace(_definitionId) || string.IsNullOrWhiteSpace(_slotId)
				|| _approachPoint == null || _performAnchor == null || _actions == null || _actions.Length == 0 || !AdditionalReservationsAreValid())
			{
				Debug.LogWarning("InteractionPoint needs target id, definition id, slot id, approach point, perform anchor and at least one action.", this);
			}
		}

		private bool AdditionalReservationsAreValid()
		{
			if (_additionalReservations == null)
			{
				return true;
			}

			HashSet<string> slotIds = new HashSet<string>();

			if (!slotIds.Add(_slotId))
			{
				return false;
			}

			foreach (InteractionPoint additional in _additionalReservations)
			{
				if (additional == null || additional == this || string.IsNullOrWhiteSpace(additional.TargetId)
					|| string.IsNullOrWhiteSpace(additional.SlotId) || !slotIds.Add(additional.SlotId))
				{
					return false;
				}
			}

			return true;
		}
	}
}
