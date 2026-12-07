using LifeSim.Application.Text;
using LifeSim.Interaction.Domain;
using UnityEngine;

namespace LifeSim.Interaction.Content
{
	[CreateAssetMenu(fileName = "Action", menuName = "LifeSim/Action Definition")]
	public sealed class ActionDefinitionAsset : ScriptableObject
	{
		[SerializeField] private string _id;
		[SerializeField] private string _poseKey;
		[SerializeField, Min(1)] private int _durationTicks = 50;
		[SerializeField, Min(1)] private int _approachTimeoutTicks = 300;

		public string Id => _id;

		public string LabelKey => TextKeys.ActionName(_id);

		public string PoseKey => _poseKey;

		public ActionDefinition ToDefinition()
		{
			return new ActionDefinition(_id, LabelKey, _poseKey, _durationTicks, _approachTimeoutTicks);
		}
	}
}
