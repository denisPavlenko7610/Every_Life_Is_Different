using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace LifeSim.Editor.Interaction
{
	internal static class PersonNavMeshAgentType
	{
		public const string Name = "Person";

		private const string SettingsPath = "ProjectSettings/NavMeshAreas.asset";
		private const float Radius = 0.25f;
		private const float Height = 1.8f;
		private const float Climb = 0.4f;
		private const float Slope = 45f;

		public static bool TryFindId(out int agentTypeId)
		{
			int count = NavMesh.GetSettingsCount();

			for (int index = 0; index < count; index++)
			{
				int candidate = NavMesh.GetSettingsByIndex(index).agentTypeID;

				if (NavMesh.GetSettingsNameFromID(candidate) == Name)
				{
					agentTypeId = candidate;

					return true;
				}
			}

			agentTypeId = 0;

			return false;
		}

		public static int EnsureId(out bool created)
		{
			created = false;

			if (TryFindId(out int existing))
			{
				return existing;
			}

			UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(SettingsPath);

			if (assets.Length == 0)
			{
				throw new InvalidOperationException("Cannot read " + SettingsPath + " to register the NavMesh agent type " + Name + ".");
			}

			NavMeshBuildSettings settings = NavMesh.CreateSettings();
			SerializedObject serialized = new SerializedObject(assets[0]);
			SerializedProperty entries = serialized.FindProperty("m_Settings");
			SerializedProperty names = serialized.FindProperty("m_SettingNames");

			for (int index = 0; index < entries.arraySize; index++)
			{
				SerializedProperty entry = entries.GetArrayElementAtIndex(index);

				if (entry.FindPropertyRelative("agentTypeID").intValue != settings.agentTypeID)
				{
					continue;
				}

				entry.FindPropertyRelative("agentRadius").floatValue = Radius;
				entry.FindPropertyRelative("agentHeight").floatValue = Height;
				entry.FindPropertyRelative("agentClimb").floatValue = Climb;
				entry.FindPropertyRelative("agentSlope").floatValue = Slope;
				names.GetArrayElementAtIndex(index).stringValue = Name;
			}

			serialized.ApplyModifiedPropertiesWithoutUndo();
			AssetDatabase.SaveAssets();
			created = true;

			return settings.agentTypeID;
		}
	}
}
