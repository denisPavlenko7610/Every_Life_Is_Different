using LifeSim.Gameplay.Economy;
using UnityEngine;

namespace LifeSim.Presentation.Interaction
{
	[CreateAssetMenu(fileName = "Action", menuName = "LifeSim/Action Definition")]
	public sealed class ActionDefinitionAsset : ScriptableObject
	{
		[SerializeField] private string _id;
		[SerializeField] private string _poseKey;
		[SerializeField, Min(0)] private long _costMinorUnits;
		[SerializeField] private bool _requiresConfirmation;
		[SerializeField] private bool _hideActorWhilePerforming;

		public string Id => _id;

		public string LabelKey => LifeSim.Gameplay.Content.ContentTextKeys.Name("action", _id);

		public string PoseKey => _poseKey;

		public Money Cost => Money.FromMinorUnits(_costMinorUnits);

		public bool RequiresConfirmation => _requiresConfirmation;

		public bool HideActorWhilePerforming => _hideActorWhilePerforming;
	}
}
