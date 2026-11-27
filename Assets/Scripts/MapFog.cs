using CarX.Modding.Creator.Runtime;
using UnityEngine;

// Fog of the map in the game: exported into the mod meta. Without this component, or with the fog off,
// the map keeps the fog of the game's map profile. Values are clamped to the game limits on export
[DisallowMultipleComponent]
public class MapFog : MonoBehaviour
{
	[SerializeField] private bool m_enabled = true;
	[SerializeField, Range(ModFogMeta.MinDensity, ModFogMeta.MaxDensity)] private float m_density = ModFogMeta.DefaultDensity;
	[SerializeField, Range(ModFogMeta.MinStartDistance, ModFogMeta.MaxStartDistance)] private float m_startDistance = ModFogMeta.DefaultStartDistance;
	[SerializeField, Range(ModFogMeta.MinBaseHeight, ModFogMeta.MaxBaseHeight)] private float m_baseHeight = ModFogMeta.DefaultBaseHeight;
	[SerializeField, Range(ModFogMeta.MinHeightFalloff, ModFogMeta.MaxHeightFalloff)] private float m_heightFalloff = ModFogMeta.DefaultHeightFalloff;
	[SerializeField, ColorUsage(showAlpha: false)] private Color m_inscatteringColor = ModFogMeta.DefaultInscatteringColor;

	public ModFogMeta ToMeta()
	{
		// isActiveAndEnabled is false in edit mode for a script without ExecuteAlways: the export runs in edit mode
		bool isFogOn = m_enabled && enabled && gameObject.activeInHierarchy;

		var meta = new ModFogMeta
		{
			enabled = isFogOn,
			density = m_density,
			startDistance = m_startDistance,
			baseHeight = m_baseHeight,
			heightFalloff = m_heightFalloff,
			inscatteringColor = m_inscatteringColor
		};

		return meta.Clamped();
	}

	private void Reset()
	{
		m_enabled = true;
		m_density = ModFogMeta.DefaultDensity;
		m_startDistance = ModFogMeta.DefaultStartDistance;
		m_baseHeight = ModFogMeta.DefaultBaseHeight;
		m_heightFalloff = ModFogMeta.DefaultHeightFalloff;
		m_inscatteringColor = ModFogMeta.DefaultInscatteringColor;
	}
}
