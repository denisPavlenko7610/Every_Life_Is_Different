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

		public string TargetId => _targetId;

		public string DefinitionId => _definitionId;

		public string SlotId => _slotId;

		public string LabelKey => ContentTextKeys.Name("item", _definitionId);

		public ActionDefinitionAsset[] Actions => _actions;

		public Vector3 ApproachPosition => _approachPoint.position;

		public Quaternion ApproachRotation => _approachPoint.rotation;

		public Vector3 AnchorPosition => _performAnchor.position;

		public Quaternion AnchorRotation => _performAnchor.rotation;

		private void OnValidate()
		{
			if (string.IsNullOrWhiteSpace(_targetId) || string.IsNullOrWhiteSpace(_definitionId) || string.IsNullOrWhiteSpace(_slotId) || _approachPoint == null || _performAnchor == null || _actions == null || _actions.Length == 0)
			{
				Debug.LogWarning("InteractionPoint needs target id, definition id, slot id, approach point, perform anchor and at least one action.", this);
			}
		}
	}
}
