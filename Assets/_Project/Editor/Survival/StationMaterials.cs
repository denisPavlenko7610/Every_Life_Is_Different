using UnityEngine;

namespace LifeSim.Editor.Survival
{
	internal sealed class StationMaterials
	{
		public StationMaterials()
		{
			Enamel = CampMaterials.Ensure("M_Survival_Station_Enamel", null, new Color(0.46f, 0.6f, 0.54f), 0.35f);
			Panel = CampMaterials.Ensure("M_Survival_Station_Panel", null, new Color(0.2f, 0.25f, 0.27f), 0.25f);
			Steel = CampMaterials.Ensure("M_Survival_Station_Steel", null, new Color(0.72f, 0.75f, 0.76f), 0.55f, 0.45f);
			Brass = CampMaterials.Ensure("M_Survival_Station_Brass", null, new Color(0.82f, 0.62f, 0.3f), 0.5f, 0.4f);
			Rubber = CampMaterials.Ensure("M_Survival_Station_Rubber", null, new Color(0.13f, 0.13f, 0.14f), 0.2f);
			Red = CampMaterials.Ensure("M_Survival_Station_Red", null, new Color(0.76f, 0.24f, 0.18f), 0.35f);
			Ivory = CampMaterials.Ensure("M_Survival_Station_Ivory", null, new Color(0.93f, 0.89f, 0.78f), 0.3f);
			Tape = CampMaterials.Ensure("M_Survival_Station_Tape", null, new Color(0.36f, 0.22f, 0.15f), 0.45f);
			Screen = CampMaterials.Ensure("M_Survival_Station_Screen", null, new Color(0.05f, 0.17f, 0.16f), 0.6f, 0f, 0.6f);
			WaveAmber = CampMaterials.Ensure("M_Survival_Station_WaveAmber", null, new Color(1f, 0.72f, 0.25f), 0.2f, 0f, 1.6f);
			WaveMint = CampMaterials.Ensure("M_Survival_Station_WaveMint", null, new Color(0.35f, 0.95f, 0.72f), 0.2f, 0f, 1.6f);
			WaveSky = CampMaterials.Ensure("M_Survival_Station_WaveSky", null, new Color(0.45f, 0.75f, 1f), 0.2f, 0f, 1.6f);
		}

		public Material Enamel { get; }

		public Material Panel { get; }

		public Material Steel { get; }

		public Material Brass { get; }

		public Material Rubber { get; }

		public Material Red { get; }

		public Material Ivory { get; }

		public Material Tape { get; }

		public Material Screen { get; }

		public Material WaveAmber { get; }

		public Material WaveMint { get; }

		public Material WaveSky { get; }
	}
}
