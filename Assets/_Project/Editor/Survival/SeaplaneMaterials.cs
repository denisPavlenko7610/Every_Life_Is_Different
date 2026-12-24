using UnityEngine;

namespace LifeSim.Editor.Survival
{
	internal sealed class SeaplaneMaterials
	{
		public SeaplaneMaterials()
		{
			Cream = CampMaterials.Ensure("M_Survival_Plane_Cream", null, new Color(0.93f, 0.9f, 0.82f), 0.4f);
			Blue = CampMaterials.Ensure("M_Survival_Plane_Blue", null, new Color(0.24f, 0.46f, 0.56f), 0.4f);
			Coral = CampMaterials.Ensure("M_Survival_Plane_Coral", null, new Color(0.86f, 0.36f, 0.26f), 0.4f);
			Interior = CampMaterials.Ensure("M_Survival_Plane_Interior", null, new Color(0.8f, 0.76f, 0.67f), 0.15f);
			Floor = CampMaterials.Ensure("M_Survival_Plane_Floor", null, new Color(0.36f, 0.38f, 0.4f), 0.1f);
			Fabric = CampMaterials.Ensure("M_Survival_Plane_Fabric", null, new Color(0.3f, 0.45f, 0.5f), 0.08f);
			Glass = CampMaterials.EnsureTransparent("M_Survival_Plane_Glass", new Color(0.72f, 0.88f, 0.93f, 0.22f), 0.9f);
			Light = CampMaterials.Ensure("M_Survival_Plane_Light", null, new Color(1f, 0.93f, 0.78f), 0.3f, 0f, 1.2f);
			Details = new StationMaterials();
		}

		public Material Cream { get; }

		public Material Blue { get; }

		public Material Coral { get; }

		public Material Interior { get; }

		public Material Floor { get; }

		public Material Fabric { get; }

		public Material Glass { get; }

		public Material Light { get; }

		public StationMaterials Details { get; }
	}
}
