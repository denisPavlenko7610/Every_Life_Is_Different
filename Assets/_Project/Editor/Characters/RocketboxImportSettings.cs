using System;
using UnityEditor;

namespace LifeSim.Editor.Characters
{
	public sealed class RocketboxImportSettings : AssetPostprocessor
	{
		public const string SourceFolder = "Assets/ThirdPartyAssets/Characters/Microsoft Rocketbox";

		private const string NormalMarker = "_normal";

		private bool IsRocketbox => assetPath.StartsWith(SourceFolder + "/", StringComparison.Ordinal);

		private void OnPreprocessModel()
		{
			if (!IsRocketbox || !assetImporter.importSettingsMissing)
			{
				return;
			}

			ModelImporter importer = (ModelImporter)assetImporter;
			importer.animationType = ModelImporterAnimationType.Generic;
			importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
			importer.importAnimation = false;
			importer.importBlendShapes = false;
			importer.importCameras = false;
			importer.importLights = false;
			importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
			importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
		}

		private void OnPreprocessTexture()
		{
			if (!IsRocketbox || !assetImporter.importSettingsMissing)
			{
				return;
			}

			TextureImporter importer = (TextureImporter)assetImporter;
			bool isNormal = assetPath.IndexOf(NormalMarker, StringComparison.OrdinalIgnoreCase) >= 0;
			importer.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;

			if (!isNormal && assetPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
			{
				importer.alphaIsTransparency = true;
				importer.mipMapsPreserveCoverage = true;
				importer.alphaTestReferenceValue = CharacterPrefabBuilder.HairCutoff;
			}
		}
	}
}
